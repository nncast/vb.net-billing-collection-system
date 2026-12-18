Public Class frmPayments
    Public selectedPaymentID As Integer = -1

    Private Sub frmPayments_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        loadform()
    End Sub

    Public Sub loadform()
        selectedPaymentID = -1
        fillPayments()
    End Sub

    Public Sub fillPayments()
        Dim query As String = "SELECT p.id AS payment_id, CONCAT(c.fname, ' ', c.lname) AS fullname, p.billid, p.date, p.amount, b.amount AS bill_amount " &
                              "FROM tblpayments p " &
                              "LEFT JOIN tblbills b ON p.billid = b.id " &
                              "LEFT JOIN tblreadings r ON b.readingid = r.id " &
                              "LEFT JOIN tblconsumers c ON r.consumerid = c.id " &
                              "ORDER BY p.billid, p.date ASC, p.id ASC"

        GetQuery(query, "payments")
        lvpayments.Items.Clear()

        Dim search As String = txtsearch.Text.Trim().ToLower()
        Dim cumulativePaid As New Dictionary(Of Integer, Decimal)

        ' The running balance needs every payment of a bill, so filter only after computing it.
        For Each r As DataRow In ds.Tables("payments").Rows
            Dim billId As Integer = CInt(r("billid"))
            Dim paymentAmount As Decimal = CDec(r("amount"))
            Dim billAmount As Decimal = CDec(r("bill_amount"))

            If Not cumulativePaid.ContainsKey(billId) Then
                cumulativePaid(billId) = 0
            End If
            cumulativePaid(billId) += paymentAmount

            Dim balance As Decimal = billAmount - cumulativePaid(billId)
            Dim name As String = r("fullname").ToString()

            If search <> "" AndAlso Not name.ToLower().Contains(search) AndAlso billId.ToString() <> search Then Continue For

            With lvpayments.Items.Add(r("payment_id").ToString())
                .SubItems.Add(billId.ToString())
                .SubItems.Add(name)
                .SubItems.Add(CDate(r("date")).ToShortDateString())
                .SubItems.Add(Format(paymentAmount, "N2"))
                .SubItems.Add(Format(balance, "N2"))
            End With
        Next
    End Sub

    ' New, Update and the list's double-click all go through the same dialog:
    ' it takes the payment id -- 0 to record a new one -- and answers with its
    ' DialogResult.
    Private Sub OpenPayment(recordId As Integer)
        Using dlg As New DlgPayment()
            dlg.RecordID = recordId
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                fillPayments()
                selectedPaymentID = -1
            End If
        End Using
    End Sub

    Private Sub btnnew_Click(sender As Object, e As EventArgs) Handles btnnew.Click
        OpenPayment(0)
    End Sub

    Private Sub btnupdate_Click(sender As Object, e As EventArgs) Handles btnupdate.Click
        If selectedPaymentID = -1 Then
            MsgBox("Select a payment first.", MsgBoxStyle.Information)
            Exit Sub
        End If
        OpenPayment(selectedPaymentID)
    End Sub

    Private Sub lvpayments_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvpayments.SelectedIndexChanged
        If lvpayments.SelectedItems.Count = 0 Then
            selectedPaymentID = -1
            Exit Sub
        End If
        selectedPaymentID = CInt(lvpayments.SelectedItems(0).SubItems(0).Text)
    End Sub

    Private Sub lvpayments_DoubleClick(sender As Object, e As EventArgs) Handles lvpayments.DoubleClick
        If lvpayments.SelectedItems.Count = 0 Then Exit Sub
        OpenPayment(CInt(lvpayments.SelectedItems(0).SubItems(0).Text))
    End Sub

    Private Sub btndelete_Click(sender As Object, e As EventArgs) Handles btndelete.Click
        If selectedPaymentID = -1 Then
            MsgBox("Select a payment to delete.", MsgBoxStyle.Information)
            Exit Sub
        End If

        If MsgBox("Delete selected payment?", MsgBoxStyle.Question + MsgBoxStyle.YesNo) = MsgBoxResult.Yes Then
            Dim billId As Integer = CInt(lvpayments.SelectedItems(0).SubItems(1).Text)
            Try
                BillingLogic.DeletePayment(selectedPaymentID, billId)
            Catch ex As Exception
                MsgBox(ex.Message, MsgBoxStyle.Critical)
                Exit Sub
            End Try

            Toast.Notify("Payment deleted.")
            selectedPaymentID = -1
            fillPayments()
        End If
    End Sub

    Private Sub txtsearch_TextChanged(sender As Object, e As EventArgs) Handles txtsearch.TextChanged
        fillPayments()
    End Sub

    ' Window resizing. Holds the window to the size this layout was drawn
    ' for, and keeps the drawn panels in step with the anchored ones.
    Private Sub ResponsiveLoad(sender As Object, e As EventArgs) Handles MyBase.Load
        Responsive.Hold(Me)
        Responsive.Fill(Me.lvpayments)
        Responsive.Follow(Me.rec, Responsive.Follows.Width Or Responsive.Follows.Height)
    End Sub
End Class
