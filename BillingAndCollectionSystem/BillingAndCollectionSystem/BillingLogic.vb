' Reading, bill and payment operations. A bill, the payments on it and the
' status it carries are one thing, so each operation here runs in a single
' transaction and the stored status is always recalculated from the payments
' rather than trusted from the form. Rule violations are thrown as
' ApplicationException with a message that can be shown to the user as it is;
' the forms only check their own controls before calling in.
Module BillingLogic

    ' What saving a bill did, so the caller can say so.
    Public Class BillSaved
        Public BillID As Integer
        Public AutoPayment As Decimal
        Public FinalStatus As String
    End Class

    ' A bill's status always follows the payments recorded against it.
    Public Function BillStatus(amount As Decimal, totalPaid As Decimal) As String
        If totalPaid >= amount Then Return "Paid"
        If totalPaid > 0 Then Return "Partial"
        Return "Unpaid"
    End Function

    Public Function TotalPaid(billId As Integer, Optional excludePaymentId As Integer = -1) As Decimal
        Return Convert.ToDecimal(GetValue("SELECT IFNULL(SUM(amount), 0) FROM tblpayments WHERE billid = @b AND id <> @p",
                                          P("@b", billId), P("@p", excludePaymentId)))
    End Function

    Public Function RemainingBalance(billId As Integer, Optional excludePaymentId As Integer = -1) As Decimal
        Dim amount As Object = GetValue("SELECT amount FROM tblbills WHERE id = @b", P("@b", billId))
        If amount Is Nothing Then Throw New ApplicationException("That bill no longer exists.")
        Return Convert.ToDecimal(amount) - TotalPaid(billId, excludePaymentId)
    End Function

    ' Writes a bill for a reading, or rewrites an existing one. Pass 0 as
    ' billId to add. Marking a bill Paid records a payment for whatever is
    ' still owed, and the status that ends up stored is the one the payments
    ' justify, which is not always the one that was asked for.
    Public Function SaveBill(billId As Integer, readingId As Integer, dueDate As Date, amount As Decimal, requestedStatus As String) As BillSaved
        If amount < 0 Then
            Throw New ApplicationException("The amount cannot be negative.")
        End If

        GetQuery("SELECT prev, curr FROM tblreadings WHERE id = @id", "reading_for_bill", P("@id", readingId))
        If ds.Tables("reading_for_bill").Rows.Count = 0 Then
            Throw New ApplicationException("Reading #" & readingId & " does not exist.")
        End If

        Dim prev As Decimal = Convert.ToDecimal(ds.Tables("reading_for_bill").Rows(0)("prev"))
        Dim curr As Decimal = Convert.ToDecimal(ds.Tables("reading_for_bill").Rows(0)("curr"))
        If curr < prev Then
            Throw New ApplicationException("Invalid reading: the current reading cannot be less than the previous one.")
        End If

        If CInt(GetValue("SELECT COUNT(*) FROM tblbills WHERE readingid = @r AND id <> @id",
                         P("@r", readingId), P("@id", If(billId > 0, billId, -1)))) > 0 Then
            Throw New ApplicationException("A bill for this reading already exists.")
        End If

        Dim adding As Boolean = billId <= 0
        Dim result As New BillSaved With {.AutoPayment = 0}

        BeginTransaction()
        Try
            If adding Then
                Execute("INSERT INTO tblbills (readingid, duedate, amount, status) VALUES (@r, @due, @amount, 'Unpaid')",
                        P("@r", readingId), P("@due", dueDate.ToString("yyyy-MM-dd")), P("@amount", amount))
                result.BillID = GetLastInsertedID()
            Else
                result.BillID = billId
                If CInt(GetValue("SELECT COUNT(*) FROM tblbills WHERE id = @id", P("@id", billId))) = 0 Then
                    Throw New ApplicationException("That bill no longer exists.")
                End If
                Execute("UPDATE tblbills SET readingid = @r, duedate = @due, amount = @amount WHERE id = @id",
                        P("@r", readingId), P("@due", dueDate.ToString("yyyy-MM-dd")), P("@amount", amount), P("@id", billId))
            End If

            Dim paid As Decimal = TotalPaid(result.BillID)

            If requestedStatus = "Paid" AndAlso paid < amount Then
                result.AutoPayment = amount - paid
                Execute("INSERT INTO tblpayments (billid, date, amount) VALUES (@b, CURDATE(), @amount)",
                        P("@b", result.BillID), P("@amount", result.AutoPayment))
                paid = amount
            End If

            result.FinalStatus = BillStatus(amount, paid)
            Execute("UPDATE tblbills SET status = @status WHERE id = @id", P("@status", result.FinalStatus), P("@id", result.BillID))

            LogActivity("Bills", If(adding, "Created bill", "Updated bill"), result.BillID)
            CommitTransaction()
            Return result
        Catch
            RollbackTransaction()
            Throw
        End Try
    End Function

    Public Function PaymentCountFor(billId As Integer) As Integer
        Return CInt(GetValue("SELECT COUNT(*) FROM tblpayments WHERE billid = @b", P("@b", billId)))
    End Function

    ' Removes a bill and every payment recorded against it.
    Public Sub DeleteBill(billId As Integer)
        BeginTransaction()
        Try
            Execute("DELETE FROM tblpayments WHERE billid = @b", P("@b", billId))
            Execute("DELETE FROM tblbills WHERE id = @b", P("@b", billId))

            LogActivity("Bills", "Deleted bill", billId)
            CommitTransaction()
        Catch
            RollbackTransaction()
            Throw
        End Try
    End Sub

    ' Records a payment against a bill, or rewrites one. Pass 0 as paymentId
    ' to add. A bill can never be paid more than it is worth.
    Public Sub SavePayment(paymentId As Integer, billId As Integer, payDate As Date, amount As Decimal)
        If amount <= 0 Then
            Throw New ApplicationException("A payment has to be more than zero.")
        End If
        If amount > RemainingBalance(billId, If(paymentId > 0, paymentId, -1)) Then
            Throw New ApplicationException("That payment is more than the bill still owes.")
        End If

        Dim adding As Boolean = paymentId <= 0

        BeginTransaction()
        Try
            If adding Then
                Execute("INSERT INTO tblpayments (billid, date, amount) VALUES (@b, @d, @a)",
                        P("@b", billId), P("@d", payDate.ToString("yyyy-MM-dd")), P("@a", amount))
                paymentId = GetLastInsertedID()
            Else
                Execute("UPDATE tblpayments SET date = @d, amount = @a WHERE id = @id",
                        P("@d", payDate.ToString("yyyy-MM-dd")), P("@a", amount), P("@id", paymentId))
            End If

            RefreshBillStatus(billId)

            LogActivity("Payments", If(adding, "Recorded payment", "Updated payment"), paymentId)
            CommitTransaction()
        Catch
            RollbackTransaction()
            Throw
        End Try
    End Sub

    Public Sub DeletePayment(paymentId As Integer, billId As Integer)
        BeginTransaction()
        Try
            Execute("DELETE FROM tblpayments WHERE id = @id", P("@id", paymentId))
            RefreshBillStatus(billId)

            LogActivity("Payments", "Deleted payment", paymentId)
            CommitTransaction()
        Catch
            RollbackTransaction()
            Throw
        End Try
    End Sub

    ' The bill a reading was billed on, or 0 when it has not been billed.
    Public Function BillForReading(readingId As Integer) As Integer
        Dim id As Object = GetValue("SELECT id FROM tblbills WHERE readingid = @r", P("@r", readingId))
        If id Is Nothing Then Return 0
        Return CInt(id)
    End Function

    ' Removes a reading, together with the bill raised on it and that bill's
    ' payments, so nothing is left pointing at a reading that is gone.
    Public Sub DeleteReading(readingId As Integer)
        BeginTransaction()
        Try
            Dim billId As Integer = BillForReading(readingId)
            If billId > 0 Then
                Execute("DELETE FROM tblpayments WHERE billid = @b", P("@b", billId))
                Execute("DELETE FROM tblbills WHERE id = @b", P("@b", billId))
            End If
            Execute("DELETE FROM tblreadings WHERE id = @r", P("@r", readingId))

            LogActivity("Readings", "Deleted reading", readingId)
            CommitTransaction()
        Catch
            RollbackTransaction()
            Throw
        End Try
    End Sub

    ' Recalculates a bill's status from its payments. Runs inside the caller's
    ' transaction.
    Private Sub RefreshBillStatus(billId As Integer)
        Dim amount As Object = GetValue("SELECT amount FROM tblbills WHERE id = @b", P("@b", billId))
        If amount Is Nothing Then Return
        Execute("UPDATE tblbills SET status = @s WHERE id = @b",
                P("@s", BillStatus(Convert.ToDecimal(amount), TotalPaid(billId))), P("@b", billId))
    End Sub

End Module
