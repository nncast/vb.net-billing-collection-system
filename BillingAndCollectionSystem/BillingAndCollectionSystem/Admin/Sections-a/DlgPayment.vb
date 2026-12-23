' Recording and editing a payment both happen here. The caller sets RecordID
' -- 0 to record a new one, a payment id to edit -- and reads the
' DialogResult.
'
' Payments are taken one after another, so a new one does not close the
' dialog: it saves and leaves the pending bills ready for the next. The
' dialog answers OK if anything at all was written.
Public Class DlgPayment
    ' 0 means a new payment.
    Public Property RecordID As Integer

    Private savedAny As Boolean = False
    ' The bill this payment settles. A payment stays on its bill, so editing
    ' one never changes it.
    Private billId As Integer = -1

    Private Sub DlgPayment_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' The bill is picked from the pending-bills list, never typed.
        txtbillid.ReadOnly = True
        clearFields()

        If RecordID > 0 Then
            Me.Text = "Edit payment"
            lbltitle.Text = "Edit payment"
            lblrecordid.Text = "#" & RecordID.ToString()
            ' A payment stays on its bill, so only the date and amount move.
            pnlinput2.Enabled = False
            LoadRecord()
        Else
            Me.Text = "New payment"
            lbltitle.Text = "New payment"
            lblrecordid.Text = "new"
            fillBills()
        End If
    End Sub

    Private Sub LoadRecord()
        GetQuery("SELECT billid, date, amount FROM tblpayments WHERE id = @id", "dlgpay", P("@id", RecordID))
        If ds.Tables("dlgpay").Rows.Count = 0 Then
            MsgBox("That payment is no longer there.", MsgBoxStyle.Information)
            Me.DialogResult = DialogResult.Cancel
            Me.Close()
            Exit Sub
        End If

        Dim r As DataRow = ds.Tables("dlgpay").Rows(0)
        billId = CInt(r("billid"))
        txtbillid.Text = billId.ToString()
        dtpdate.Value = CDate(r("date"))
        txtamount.Text = Format(CDec(r("amount")), "N2")
        ' What the bill still owes, ignoring this payment.
        lblremaining.Text = "₱ " & Format(RemainingBalance(billId, RecordID), "N2")
    End Sub

    ' The bills that still owe something.
    Public Sub fillBills()
        Dim query As String = "SELECT b.id, CONCAT(c.fname, ' ', c.lname) AS fullname, b.duedate, b.amount, b.status " &
                              "FROM tblbills b LEFT JOIN tblreadings r ON b.readingid = r.id " &
                              "LEFT JOIN tblconsumers c ON r.consumerid = c.id " &
                              "WHERE b.status IN ('Unpaid', 'Partial')"
        If txtsearchbill.Text.Trim() <> "" Then
            query &= " AND (c.fname LIKE @s OR c.lname LIKE @s OR b.id LIKE @s)"
        End If
        query &= " ORDER BY b.duedate ASC"
        GetQuery(query, "bills", P("@s", "%" & txtsearchbill.Text.Trim() & "%"))

        lvbills.Items.Clear()
        For Each r As DataRow In ds.Tables("bills").Rows
            With lvbills.Items.Add(r("id").ToString())
                .SubItems.Add(r("fullname").ToString())
                .SubItems.Add(CDate(r("duedate")).ToShortDateString())
                .SubItems.Add(Format(CDec(r("amount")), "N2"))
                .SubItems.Add(r("status").ToString())
            End With
        Next
    End Sub

    ' Picking a pending bill fills in what it still owes, because most
    ' payments settle the whole balance.
    Private Sub lvbills_DoubleClick(sender As Object, e As EventArgs) Handles lvbills.DoubleClick
        If lvbills.SelectedItems.Count = 0 Then Exit Sub

        billId = CInt(lvbills.SelectedItems(0).SubItems(0).Text)
        txtbillid.Text = billId.ToString()
        Dim remaining As Decimal = RemainingBalance(billId)
        lblremaining.Text = "₱ " & Format(remaining, "N2")
        txtamount.Text = remaining.ToString("0.00")
        txtamount.Focus()
        txtamount.InnerTextBox.SelectAll()
    End Sub

    ' Enter in the amount saves the payment.
    Private Sub txtamount_KeyDown(sender As Object, e As KeyEventArgs) Handles txtamount.KeyDown
        If e.KeyCode = Keys.Enter Then
            btnsave.PerformClick()
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub txtsearchbill_TextChanged(sender As Object, e As EventArgs) Handles txtsearchbill.TextChanged
        fillBills()
    End Sub

    Private Sub btnsave_Click(sender As Object, e As EventArgs) Handles btnsave.Click
        Dim payAmount As Decimal
        If billId = -1 Then
            Ui.Refuse(txtbillid, "Double-click a bill.")
            Exit Sub
        End If

        If Not Ui.AllFilled(dtpdate, txtamount) Then Exit Sub

        ' The field says itself what is wrong with a date it cannot read.
        If Not dtpdate.IsValid Then
            dtpdate.Focus()
            Exit Sub
        End If

        If Not Decimal.TryParse(txtamount.Text.Trim(), payAmount) Then
            Ui.Refuse(txtamount, "Enter an amount.")
            Exit Sub
        End If

        If payAmount <= 0 Then
            Ui.Refuse(txtamount, "Must be above zero.")
            Exit Sub
        End If

        Try
            BillingLogic.SavePayment(RecordID, billId, dtpdate.Value.Value, payAmount)
        Catch ex As Exception
            MsgBox(ex.Message, MsgBoxStyle.Critical)
            Exit Sub
        End Try

        Toast.Notify(If(RecordID > 0, "Payment updated successfully!", "Payment added successfully!"))
        savedAny = True

        If RecordID > 0 Then
            Me.DialogResult = DialogResult.OK
            Me.Close()
            Exit Sub
        End If

        ' Payments are taken one after another: stay ready for the next bill.
        clearFields()
        fillBills()
    End Sub

    Private Sub btncancel_Click(sender As Object, e As EventArgs) Handles btncancel.Click
        Me.DialogResult = If(savedAny, DialogResult.OK, DialogResult.Cancel)
        Me.Close()
    End Sub

    Public Sub clearFields()
        txtamount.Text = ""
        txtbillid.Text = ""
        lblremaining.Text = "₱ 0.00"
        dtpdate.Value = Today
        billId = -1
    End Sub
End Class
