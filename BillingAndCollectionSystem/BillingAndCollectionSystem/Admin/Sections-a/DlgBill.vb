' Creating and editing a bill both happen here. The caller sets RecordID -- 0
' to create, a bill id to edit -- and reads the DialogResult.
'
' Bills go out in batches, so a new one does not close the dialog: it saves,
' clears, and leaves the unbilled readings list ready for the next one. The
' dialog answers OK if anything at all was written.
Public Class DlgBill
    ' 0 means a new bill.
    Public Property RecordID As Integer

    Private savedAny As Boolean = False

    Private Sub DlgBill_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' Only the listed statuses are valid; "Partial" is set automatically from payments.
        cmbstatus.DropDownStyle = ComboBoxStyle.DropDownList
        cmbstatus.SelectedIndex = 0
        fillReadings()

        If RecordID > 0 Then
            Me.Text = "Edit bill"
            lbltitle.Text = "Edit bill"
            lblrecordid.Text = "#" & RecordID.ToString()
            LoadRecord()
        Else
            Me.Text = "New bill"
            lbltitle.Text = "New bill"
            lblrecordid.Text = "new"
            dtpdate.Value = Today
        End If
    End Sub

    Private Sub LoadRecord()
        GetQuery("SELECT readingid, duedate, amount, status FROM tblbills WHERE id = @id", "dlgbill", P("@id", RecordID))
        If ds.Tables("dlgbill").Rows.Count = 0 Then
            MsgBox("That bill is no longer there.", MsgBoxStyle.Information)
            Me.DialogResult = DialogResult.Cancel
            Me.Close()
            Exit Sub
        End If

        Dim r As DataRow = ds.Tables("dlgbill").Rows(0)
        txtreadid.Text = r("readingid").ToString()
        dtpdate.Value = CDate(r("duedate"))
        txtamount.Text = Format(CDec(r("amount")), "N2")
        ' "Partial" isn't selectable; it is recalculated from the payments when saving.
        cmbstatus.SelectedItem = If(r("status").ToString() = "Paid", "Paid", "Unpaid")
    End Sub

    ' The readings that have no bill yet, so one can be picked to bill.
    Public Sub fillReadings()
        Dim q As String = "SELECT r.id, CONCAT(c.fname, ' ', c.lname) AS fullname, r.date, r.prev, r.curr " &
                          "FROM tblreadings r " &
                          "LEFT JOIN tblconsumers c ON r.consumerid = c.id " &
                          "WHERE r.id NOT IN (SELECT readingid FROM tblbills WHERE id <> @self)"

        If txtsearchread.Text.Trim() <> "" Then
            q &= " AND (c.fname LIKE @s OR c.lname LIKE @s)"
        End If

        q &= " ORDER BY r.date DESC"
        GetQuery(q, "readings", P("@self", If(RecordID > 0, RecordID, -1)), P("@s", "%" & txtsearchread.Text.Trim() & "%"))

        lvreadings.Items.Clear()
        For Each r As DataRow In ds.Tables("readings").Rows
            With lvreadings.Items.Add(r("id").ToString())
                .SubItems.Add(r("fullname").ToString())
                .SubItems.Add(CDate(r("date")).ToShortDateString())
                .SubItems.Add(r("prev").ToString())
                .SubItems.Add(r("curr").ToString())
            End With
        Next
    End Sub

    ' Picking a reading prices it with the newest rate and sets a due date.
    Private Sub lvreadings_DoubleClick(sender As Object, e As EventArgs) Handles lvreadings.DoubleClick
        If lvreadings.SelectedItems.Count = 0 Then Exit Sub

        Dim readingId As Integer = CInt(lvreadings.SelectedItems(0).SubItems(0).Text)

        Dim rateValue As Object = GetValue("SELECT rate FROM tblrates ORDER BY id DESC LIMIT 1")
        If rateValue Is Nothing Then
            MsgBox("No rate has been set yet. Add a rate under Others > Rate first.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        Dim usage As Decimal = Convert.ToDecimal(GetValue("SELECT curr - prev FROM tblreadings WHERE id = @id", P("@id", readingId)))
        Dim rate As Decimal = Convert.ToDecimal(rateValue)

        txtreadid.Text = readingId.ToString()
        txtamount.Text = (usage * rate).ToString("N2")
        dtpdate.Value = CDate(lvreadings.SelectedItems(0).SubItems(2).Text).AddDays(15)
    End Sub

    Private Sub txtsearchread_TextChanged(sender As Object, e As EventArgs) Handles txtsearchread.TextChanged
        fillReadings()
    End Sub

    Private Sub btnsave_Click(sender As Object, e As EventArgs) Handles btnsave.Click
        Dim readid As Integer
        Dim amount As Decimal

        If txtreadid.Text.Trim() = "" Or txtamount.Text.Trim() = "" Then
            MsgBox("Please select a reading and compute amount.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        If Not Integer.TryParse(txtreadid.Text.Trim(), readid) Then
            MsgBox("Invalid reading ID.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        If Not Decimal.TryParse(txtamount.Text.Trim(), amount) OrElse amount < 0 Then
            MsgBox("Invalid amount format.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        If cmbstatus.SelectedIndex = -1 Then
            MsgBox("Please select a bill status.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        ' Only new bills need a future due date; an existing bill may already be overdue
        ' and still has to be editable (e.g. to mark it as paid).
        If RecordID = 0 AndAlso dtpdate.Value.Date < Today Then
            MsgBox("Due date cannot be in the past.", MsgBoxStyle.Exclamation)
            Exit Sub
        End If

        Dim requestedStatus As String = cmbstatus.SelectedItem.ToString()
        Dim saved As BillingLogic.BillSaved
        Try
            saved = BillingLogic.SaveBill(RecordID, readid, dtpdate.Value, amount, requestedStatus)
        Catch ex As Exception
            MsgBox(ex.Message, MsgBoxStyle.Critical)
            Exit Sub
        End Try

        Dim note As String = ""
        If saved.AutoPayment > 0 Then
            note = " A payment of " & saved.AutoPayment.ToString("N2") & " was recorded because it was marked as Paid."
        ElseIf saved.FinalStatus <> requestedStatus Then
            note = " Its status is " & saved.FinalStatus & ", to match the payments already recorded."
        End If
        Toast.Notify(If(RecordID > 0, "Bill updated successfully!", "Bill added successfully!") & note)

        savedAny = True

        If RecordID > 0 Then
            Me.DialogResult = DialogResult.OK
            Me.Close()
            Exit Sub
        End If

        ' Bills go out in batches: stay ready for the next reading.
        clearFields()
        fillReadings()
    End Sub

    Private Sub btncancel_Click(sender As Object, e As EventArgs) Handles btncancel.Click
        Me.DialogResult = If(savedAny, DialogResult.OK, DialogResult.Cancel)
        Me.Close()
    End Sub

    Public Sub clearFields()
        txtreadid.Clear()
        txtamount.Clear()
        cmbstatus.SelectedIndex = 0
        dtpdate.Value = Today
    End Sub
End Class
