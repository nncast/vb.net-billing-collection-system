' How the Sash.UI controls look in this app, and how the dialogs say what is
' wrong with a field.

Imports System.Drawing
Imports Sash.UI.Controls
Imports Sash.UI.Theming

Module Ui

    ' ------------------------------------------------------------------
    '  Colours
    ' ------------------------------------------------------------------
    ' The controls read these as they are created, so this runs before the first
    ' form does (ApplicationEvents.vb). The accent is the darker orange of the
    ' headings, which is dark enough to read as text and outlines. The bright
    ' orange of Save and New is set on those buttons.
    Public Sub UseTheme()
        SashTheme.Current = New SashTheme() With {
            .Surface = Color.White,
            .OnAccent = Color.White,
            .Page = Color.FromArgb(242, 241, 239),
            .SurfaceBorder = Color.FromArgb(232, 228, 227),
            .Ink = Color.FromArgb(48, 48, 48),
            .InkMuted = Color.FromArgb(90, 86, 82),
            .Accent = Color.FromArgb(163, 79, 0),
            .AccentHover = Color.FromArgb(138, 67, 0),
            .AccentPressed = Color.FromArgb(112, 54, 0),
            .AccentSubtle = Color.FromArgb(250, 240, 226),
            .Danger = Color.FromArgb(164, 35, 26),
            .DangerHover = Color.FromArgb(139, 29, 21),
            .DangerPressed = Color.FromArgb(113, 23, 17),
            .Outline = Color.FromArgb(120, 115, 110),
            .OutlineFocus = Color.FromArgb(163, 79, 0),
            .Disabled = Color.FromArgb(232, 228, 227),
            .DisabledInk = Color.FromArgb(90, 86, 82)}
    End Sub

    ' ------------------------------------------------------------------
    '  Checking a dialog's fields
    ' ------------------------------------------------------------------

    ' True when every one of these fields has something in it. Each one that does
    ' not says so underneath itself, and the cursor goes to the first.
    Public Function AllFilled(ParamArray fields() As SashField) As Boolean
        Dim first As SashField = Nothing
        For Each field As SashField In fields
            If field.Text.Trim() = "" Then
                Mark(field, "This is required.")
                If first Is Nothing Then first = field
            Else
                field.ErrorText = ""
            End If
        Next
        If first IsNot Nothing Then first.Focus()
        Return first Is Nothing
    End Function

    ' Says what is wrong under one field and puts the cursor there. Always False,
    ' so a check can end with "Return Ui.Refuse(...)".
    Public Function Refuse(field As SashField, message As String) As Boolean
        Mark(field, message)
        field.Focus()
        Return False
    End Function

    ' The message goes away as soon as the field is changed. A list needs its own
    ' event: picking an entry does not raise TextChanged.
    Private Sub Mark(field As SashField, message As String)
        field.ErrorText = message
        RemoveHandler field.TextChanged, AddressOf ClearMark
        AddHandler field.TextChanged, AddressOf ClearMark

        Dim list As SashComboBox = TryCast(field, SashComboBox)
        If list Is Nothing Then Return
        RemoveHandler list.SelectedIndexChanged, AddressOf ClearMark
        AddHandler list.SelectedIndexChanged, AddressOf ClearMark
    End Sub

    Private Sub ClearMark(sender As Object, e As EventArgs)
        DirectCast(sender, SashField).ErrorText = ""
    End Sub

End Module
