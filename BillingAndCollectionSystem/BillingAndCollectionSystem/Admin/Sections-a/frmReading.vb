Public Class frmReading
    Public selectedReadingID As Integer = -1

    Private Sub frmReading_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        loadform()
    End Sub

    Public Sub loadform()
        selectedReadingID = -1
        fill()
    End Sub

    Public Sub fill()
        Dim query As String = "SELECT r.id, CONCAT(c.fname, ' ', c.lname) AS fullname, r.date, r.prev, r.curr, (r.curr - r.prev) AS `usage`, c.id AS conid " &
                              "FROM tblreadings r LEFT JOIN tblconsumers c ON r.consumerid = c.id"
        If txtsearch.Text.Trim() <> "" Then
            query &= " WHERE c.fname LIKE @s OR c.lname LIKE @s"
        End If
        query &= " ORDER BY r.date DESC"

        GetQuery(query, "read", P("@s", "%" & txtsearch.Text.Trim() & "%"))
        lvreadings.Items.Clear()
        For Each r As DataRow In ds.Tables("read").Rows
            With lvreadings.Items.Add(r("id").ToString())
                .SubItems.Add(r("fullname").ToString())
                .SubItems.Add(CDate(r("date")).ToShortDateString())
                .SubItems.Add(r("prev").ToString())
                .SubItems.Add(r("curr").ToString())
                .SubItems.Add(r("usage").ToString())
                .SubItems.Add(r("conid").ToString())
            End With
        Next
    End Sub

    ' New, Update and the list's double-click all go through the same dialog:
    ' it takes the reading id -- 0 to add -- and answers with its DialogResult.
    Private Sub OpenReading(recordId As Integer)
        Using dlg As New DlgReading()
            dlg.RecordID = recordId
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                fill()
                selectedReadingID = -1
            End If
        End Using
    End Sub

    Private Sub btnnew_Click(sender As Object, e As EventArgs) Handles btnnew.Click
        OpenReading(0)
    End Sub

    Private Sub btnupdate_Click(sender As Object, e As EventArgs) Handles btnupdate.Click
        If selectedReadingID = -1 Then
            MsgBox("Select a reading record first.", MsgBoxStyle.Information)
            Exit Sub
        End If

        ' A bill's amount is computed from its reading, so a billed reading can't change underneath it.
        If CInt(GetValue("SELECT COUNT(*) FROM tblbills WHERE readingid = @id", P("@id", selectedReadingID))) > 0 Then
            MsgBox("This reading already has a bill. Delete the bill first if the reading needs to be corrected.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        OpenReading(selectedReadingID)
    End Sub

    Private Sub lvreadings_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvreadings.SelectedIndexChanged
        If lvreadings.SelectedItems.Count = 0 Then
            selectedReadingID = -1
            Exit Sub
        End If
        selectedReadingID = Integer.Parse(lvreadings.SelectedItems(0).SubItems(0).Text)
    End Sub

    Private Sub lvreadings_DoubleClick(sender As Object, e As EventArgs) Handles lvreadings.DoubleClick
        If lvreadings.SelectedItems.Count = 0 Then Exit Sub
        btnupdate_Click(sender, e)
    End Sub

    Private Sub btndelete_Click(sender As Object, e As EventArgs) Handles btndelete.Click
        If selectedReadingID = -1 Then
            MsgBox("Please select a reading record to delete.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        Dim billID As Integer = BillingLogic.BillForReading(selectedReadingID)

        If billID > 0 Then
            Dim paymentCount As Integer = BillingLogic.PaymentCountFor(billID)

            If paymentCount > 0 Then
                If MsgBox("This reading is linked to a bill with " & paymentCount & " payment(s). Deleting it will also delete all related transactions. Continue?", MsgBoxStyle.Critical + MsgBoxStyle.YesNo, "Confirm Deletion") <> MsgBoxResult.Yes Then
                    Exit Sub
                End If
            End If
        End If

        If MsgBox("Are you sure you want to delete this reading record?", MsgBoxStyle.Question + MsgBoxStyle.YesNo, "Delete Reading") = MsgBoxResult.Yes Then
            Try
                BillingLogic.DeleteReading(selectedReadingID)
            Catch ex As Exception
                MsgBox(ex.Message, MsgBoxStyle.Critical)
                Exit Sub
            End Try

            Toast.Notify("Reading and all related transactions deleted successfully!")
            selectedReadingID = -1
            fill()
        End If
    End Sub

    Private Sub txtsearch_TextChanged(sender As Object, e As EventArgs) Handles txtsearch.TextChanged
        fill()
    End Sub

    ' Window resizing. Holds the window to the size this layout was drawn
    ' for, and keeps the drawn panels in step with the anchored ones.
    Private Sub ResponsiveLoad(sender As Object, e As EventArgs) Handles MyBase.Load
        Responsive.Hold(Me)
        Responsive.Fill(Me.lvreadings)
        Responsive.Follow(Me.rec, Responsive.Follows.Width Or Responsive.Follows.Height)
    End Sub
End Class
