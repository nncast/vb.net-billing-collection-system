Public Class frmConsumer_a
    Public consumerId As Integer = Nothing

    Private Sub frmConsumer_a_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        loadform()
    End Sub

    Public Sub loadform()
        consumerId = Nothing
        fill()
    End Sub

    Public Sub fill()
        Dim search As String = txtsearch.Text.Trim()
        Dim query As String = "SELECT * FROM tblconsumers"

        If search <> "" Then
            query &= " WHERE id LIKE @s OR fname LIKE @s OR lname LIKE @s OR phone LIKE @s OR address LIKE @s"
        End If

        GetQuery(query, "tblconsumers", P("@s", "%" & search & "%"))

        lvconsumer.Items.Clear()

        If ds.Tables("tblconsumers").Rows.Count > 0 Then
            For Each row As DataRow In ds.Tables("tblconsumers").Rows
                With lvconsumer.Items.Add(row("id").ToString())
                    .SubItems.Add(row("fname").ToString())
                    .SubItems.Add(row("lname").ToString())
                    .SubItems.Add(row("phone").ToString())
                    .SubItems.Add(row("address").ToString())
                End With
            Next
        End If
    End Sub

    ' New, Update and the list's double-click all go through the same dialog:
    ' it takes the consumer id -- 0 to add -- and answers with its DialogResult.
    Private Sub OpenConsumer(recordId As Integer)
        Using dlg As New DlgConsumer()
            dlg.RecordID = recordId
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                fill()
                consumerId = Nothing
            End If
        End Using
    End Sub

    Private Sub btnnew_Click(sender As Object, e As EventArgs) Handles btnnew.Click
        OpenConsumer(0)
    End Sub

    Private Sub btnupdate_Click(sender As Object, e As EventArgs) Handles btnupdate.Click
        If consumerId = Nothing Then
            MsgBox("Select a consumer to update.", MsgBoxStyle.Information, "No Selection")
            Exit Sub
        End If
        OpenConsumer(consumerId)
    End Sub

    Private Sub lvconsumer_SelectedIndexChanged(sender As Object, e As EventArgs) Handles lvconsumer.SelectedIndexChanged
        If lvconsumer.SelectedItems.Count = 0 Then
            consumerId = Nothing
            Exit Sub
        End If
        consumerId = CInt(lvconsumer.SelectedItems(0).SubItems(0).Text)
    End Sub

    Private Sub lvconsumer_DoubleClick(sender As Object, e As EventArgs) Handles lvconsumer.DoubleClick
        If lvconsumer.SelectedItems.Count = 0 Then Exit Sub
        OpenConsumer(CInt(lvconsumer.SelectedItems(0).SubItems(0).Text))
    End Sub

    Private Sub btndelete_Click(sender As Object, e As EventArgs) Handles btndelete.Click
        If consumerId = Nothing Then
            MsgBox("Select a consumer to delete.", MsgBoxStyle.Information, "No Selection")
            Exit Sub
        End If

        If MsgBox("Delete this consumer and all related data?", MsgBoxStyle.Question + MsgBoxStyle.YesNo, "Confirm Delete") = MsgBoxResult.Yes Then
            ' Readings, bills and payments are removed by the ON DELETE CASCADE foreign keys.
            If SetQuery("DELETE FROM tblconsumers WHERE id = @id", P("@id", consumerId)) Then
                consumerId = Nothing
                fill()
                Toast.Notify("Consumer and all related data deleted successfully!")
            End If
        End If
    End Sub

    Private Sub txtsearch_TextChanged(sender As Object, e As EventArgs) Handles txtsearch.TextChanged
        fill()
    End Sub

    ' Window resizing. Holds the window to the size this layout was drawn
    ' for, and keeps the drawn panels in step with the anchored ones.
    Private Sub ResponsiveLoad(sender As Object, e As EventArgs) Handles MyBase.Load
        Responsive.Hold(Me)
        Responsive.Fill(Me.lvconsumer)
        Responsive.Follow(Me.rec, Responsive.Follows.Width Or Responsive.Follows.Height)
    End Sub
End Class
