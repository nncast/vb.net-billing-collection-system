Public Class frmBills
    Public selectedBillID As Integer = -1

    Private Sub frmBills_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        loadform()
    End Sub

    Public Sub loadform()
        selectedBillID = -1
        fillBills()
    End Sub

    Public Sub fillBills()
        Dim q As String = "SELECT b.id, b.readingid, c.fname, c.lname, r.date AS reading_date, b.duedate, b.amount, b.status " &
                          "FROM tblbills b " &
                          "LEFT JOIN tblreadings r ON b.readingid = r.id " &
                          "LEFT JOIN tblconsumers c ON r.consumerid = c.id"

        If txtsearch.Text.Trim() <> "" Then
            q &= " WHERE c.fname LIKE @s OR c.lname LIKE @s"
        End If
        q &= " ORDER BY b.duedate DESC"

        GetQuery(q, "bills", P("@s", "%" & txtsearch.Text.Trim() & "%"))

        lvbill.Items.Clear()
        For Each r As DataRow In ds.Tables("bills").Rows
            With lvbill.Items.Add(r("id").ToString())
                .SubItems.Add(r("readingid").ToString())
                .SubItems.Add(r("fname").ToString() & " " & r("lname").ToString())
                .SubItems.Add(CDate(r("reading_date")).ToShortDateString())
                .SubItems.Add(CDate(r("duedate")).ToShortDateString())
                .SubItems.Add(r("amount").ToString())
                .SubItems.Add(r("status").ToString())
            End With
        Next
    End Sub

    ' New, Update and the list's double-click all go through the same dialog:
    ' it takes the bill id -- 0 to create -- and answers with its DialogResult.
    Private Sub OpenBill(recordId As Integer)
        Using dlg As New DlgBill()
            dlg.RecordID = recordId
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                fillBills()
                selectedBillID = -1
            End If
        End Using
    End Sub

    Private Sub btnnew_Click(sender As Object, e As EventArgs) Handles btnnew.Click
        OpenBill(0)
    End Sub

    Private Sub btnupdate_Click(sender As Object, e As EventArgs) Handles btnupdate.Click
        If selectedBillID = -1 Then
            MsgBox("Please select a bill first.", MsgBoxStyle.Information)
            Exit Sub
        End If
        OpenBill(selectedBillID)
    End Sub

    Private Sub lvbill_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvbill.SelectedIndexChanged
        If lvbill.SelectedItems.Count = 0 Then
            selectedBillID = -1
            Exit Sub
        End If
        selectedBillID = Integer.Parse(lvbill.SelectedItems(0).SubItems(0).Text)
    End Sub

    Private Sub lvbill_DoubleClick(sender As Object, e As EventArgs) Handles lvbill.DoubleClick
        If lvbill.SelectedItems.Count = 0 Then Exit Sub
        OpenBill(Integer.Parse(lvbill.SelectedItems(0).SubItems(0).Text))
    End Sub

    Private Sub btndelete_Click(sender As Object, e As EventArgs) Handles btndelete.Click
        If selectedBillID = -1 Then
            MsgBox("Please select a bill to delete.", MsgBoxStyle.Information)
            Exit Sub
        End If

        Dim paymentCount As Integer = BillingLogic.PaymentCountFor(selectedBillID)
        If paymentCount > 0 Then
            If MsgBox("This bill has " & paymentCount & " payment(s). Deleting it will remove all related payments. Continue?", MsgBoxStyle.Critical + MsgBoxStyle.YesNo, "Confirm Deletion") <> MsgBoxResult.Yes Then
                Exit Sub
            End If
        ElseIf MsgBox("Are you sure you want to delete this bill?", MsgBoxStyle.Question + MsgBoxStyle.YesNo, "Confirm Deletion") <> MsgBoxResult.Yes Then
            Exit Sub
        End If

        Try
            BillingLogic.DeleteBill(selectedBillID)
        Catch ex As Exception
            MsgBox(ex.Message, MsgBoxStyle.Critical)
            Exit Sub
        End Try

        Toast.Notify("Bill and related payments deleted successfully.")
        selectedBillID = -1
        fillBills()
    End Sub

    Private Sub txtsearch_TextChanged(sender As Object, e As EventArgs) Handles txtsearch.TextChanged
        fillBills()
    End Sub

    ' Window resizing. Holds the window to the size this layout was drawn
    ' for, and keeps the drawn panels in step with the anchored ones.
    Private Sub ResponsiveLoad(sender As Object, e As EventArgs) Handles MyBase.Load
        Responsive.Hold(Me)
        Responsive.Fill(Me.lvbill)
        Responsive.Follow(Me.rec, Responsive.Follows.Width Or Responsive.Follows.Height)
    End Sub
End Class
