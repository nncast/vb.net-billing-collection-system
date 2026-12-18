' Adding and editing a reading both happen here. The caller sets RecordID --
' 0 to add, a reading id to edit -- and reads the DialogResult.
'
' Readings come in batches each month, so a new one does not close the dialog:
' it saves, clears, and puts the cursor back in the consumer search, ready for
' the next meter. The dialog answers OK if anything at all was written.
Public Class DlgReading
    ' 0 means a new reading.
    Public Property RecordID As Integer

    Private savedAny As Boolean = False

    Private Sub DlgReading_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' Usage is computed from the two readings, never typed.
        txtusage.ReadOnly = True
        fillConsumerList()

        If RecordID > 0 Then
            Me.Text = "Edit reading"
            lbltitle.Text = "Edit reading"
            lblrecordid.Text = "#" & RecordID.ToString()
            LoadRecord()
        Else
            Me.Text = "New reading"
            lbltitle.Text = "New reading"
            lblrecordid.Text = "new"
            dtpdate.Value = Today
            txtsearchcon.Focus()
        End If
    End Sub

    Private Sub LoadRecord()
        GetQuery("SELECT consumerid, date, prev, curr FROM tblreadings WHERE id = @id", "dlgread", P("@id", RecordID))
        If ds.Tables("dlgread").Rows.Count = 0 Then
            MsgBox("That reading is no longer there.", MsgBoxStyle.Information)
            Me.DialogResult = DialogResult.Cancel
            Me.Close()
            Exit Sub
        End If

        Dim r As DataRow = ds.Tables("dlgread").Rows(0)
        txtconid.Text = r("consumerid").ToString()
        dtpdate.Value = CDate(r("date"))
        txtprev.Text = r("prev").ToString()
        txtcurr.Text = r("curr").ToString()
    End Sub

    Public Sub fillConsumerList()
        Dim query As String = "SELECT id, CONCAT(fname, ' ', lname) AS fullname FROM tblconsumers"
        If txtsearchcon.Text.Trim() <> "" Then
            query &= " WHERE fname LIKE @s OR lname LIKE @s"
        End If
        GetQuery(query, "cons", P("@s", "%" & txtsearchcon.Text.Trim() & "%"))
        lvconsumers.Items.Clear()
        For Each r As DataRow In ds.Tables("cons").Rows
            With lvconsumers.Items.Add(r("id").ToString())
                .SubItems.Add(r("fullname").ToString())
            End With
        Next
    End Sub

    ' Picking a consumer carries their last current reading over as the new
    ' previous one, and moves the date on a month.
    Private Sub lvconsumers_DoubleClick(sender As Object, e As EventArgs) Handles lvconsumers.DoubleClick
        If lvconsumers.SelectedItems.Count = 0 Then Exit Sub

        txtconid.Text = lvconsumers.SelectedItems(0).SubItems(0).Text
        Dim consumerId As Integer = Integer.Parse(txtconid.Text)

        GetQuery("SELECT curr, date FROM tblreadings WHERE consumerid = @c ORDER BY date DESC LIMIT 1", "last", P("@c", consumerId))

        If ds.Tables("last").Rows.Count > 0 Then
            txtprev.Text = ds.Tables("last").Rows(0)("curr").ToString()
            dtpdate.Value = CDate(ds.Tables("last").Rows(0)("date")).AddMonths(1)
        Else
            txtprev.Text = "0.00"
            dtpdate.Value = Today
        End If

        txtcurr_TextChanged(Nothing, Nothing)
        txtcurr.Focus()
    End Sub

    ' Enter in the consumer search picks the first match, ready for its current reading.
    Private Sub txtsearchcon_KeyDown(sender As Object, e As KeyEventArgs) Handles txtsearchcon.KeyDown
        If e.KeyCode <> Keys.Enter OrElse lvconsumers.Items.Count = 0 Then Exit Sub
        e.SuppressKeyPress = True
        lvconsumers.Items(0).Selected = True
        lvconsumers_DoubleClick(sender, e)
    End Sub

    ' Enter in the current reading saves it.
    Private Sub txtcurr_KeyDown(sender As Object, e As KeyEventArgs) Handles txtcurr.KeyDown
        If e.KeyCode = Keys.Enter Then
            btnsave.PerformClick()
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub txtcurr_TextChanged(sender As Object, e As EventArgs) Handles txtcurr.TextChanged, txtprev.TextChanged
        Dim p As Decimal
        Dim c As Decimal
        Decimal.TryParse(txtprev.Text, p)
        Decimal.TryParse(txtcurr.Text, c)

        If c >= p Then
            txtusage.Text = (c - p).ToString("N2")
        Else
            txtusage.Text = ""
        End If
    End Sub

    Private Sub txtsearchcon_TextChanged(sender As Object, e As EventArgs) Handles txtsearchcon.TextChanged
        fillConsumerList()
    End Sub

    Private Sub btnsave_Click(sender As Object, e As EventArgs) Handles btnsave.Click
        Dim conid As Integer
        Dim prev As Decimal
        Dim curr As Decimal

        If txtconid.Text.Trim() = "" Then
            MsgBox("Please select a consumer.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        If Not Integer.TryParse(txtconid.Text.Trim(), conid) Then
            MsgBox("Invalid consumer ID.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        If txtprev.Text.Trim() = "" OrElse txtcurr.Text.Trim() = "" Then
            MsgBox("Previous and Current readings are required.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        If Not Decimal.TryParse(txtprev.Text.Trim(), prev) OrElse prev < 0 Then
            MsgBox("Previous reading must be a valid number.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        If Not Decimal.TryParse(txtcurr.Text.Trim(), curr) Then
            MsgBox("Current reading must be a valid number.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        If curr < prev Then
            MsgBox("Current reading must be greater than or equal to previous reading.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        If CInt(GetValue("SELECT COUNT(*) FROM tblconsumers WHERE id = @id", P("@id", conid))) = 0 Then
            MsgBox("Consumer #" & conid & " does not exist.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        Dim readingdate As String = dtpdate.Value.ToString("yyyy-MM-dd")
        Dim readingMonth As String = dtpdate.Value.ToString("yyyy-MM")

        ' One reading per consumer per month (the record being edited doesn't count).
        Dim sameMonth As Integer = CInt(GetValue("SELECT COUNT(*) FROM tblreadings WHERE consumerid = @c AND DATE_FORMAT(date, '%Y-%m') = @m AND id <> @id",
                                                 P("@c", conid), P("@m", readingMonth), P("@id", If(RecordID > 0, RecordID, -1))))
        If sameMonth > 0 Then
            MsgBox(If(RecordID > 0, "Another reading", "A reading") & " already exists for this consumer in " & dtpdate.Value.ToString("MMMM yyyy") & ".", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        Dim saved As Boolean
        If RecordID > 0 Then
            saved = SetQuery("UPDATE tblreadings SET consumerid = @c, date = @d, prev = @prev, curr = @curr WHERE id = @id",
                             P("@c", conid), P("@d", readingdate), P("@prev", prev), P("@curr", curr), P("@id", RecordID))
            If saved Then Toast.Notify("Reading record updated successfully!")
        Else
            saved = SetQuery("INSERT INTO tblreadings (consumerid, date, prev, curr) VALUES (@c, @d, @prev, @curr)",
                             P("@c", conid), P("@d", readingdate), P("@prev", prev), P("@curr", curr))
            If saved Then Toast.Notify("Reading record added successfully!")
        End If
        If Not saved Then Exit Sub

        savedAny = True

        If RecordID > 0 Then
            Me.DialogResult = DialogResult.OK
            Me.Close()
            Exit Sub
        End If

        ' Readings come in batches each month: stay ready for the next consumer.
        clearFields()
        txtsearchcon.SelectAll()
        txtsearchcon.Focus()
    End Sub

    Private Sub btncancel_Click(sender As Object, e As EventArgs) Handles btncancel.Click
        Me.DialogResult = If(savedAny, DialogResult.OK, DialogResult.Cancel)
        Me.Close()
    End Sub

    Public Sub clearFields()
        txtconid.Clear()
        txtprev.Clear()
        txtcurr.Clear()
        txtusage.Clear()
        dtpdate.Value = Today
    End Sub
End Class
