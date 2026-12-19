Imports System.Drawing
Imports System.Windows.Forms
Imports Microsoft.VisualBasic.PowerPacks

' Window resizing helpers.
'
' The forms in this project are laid out at fixed coordinates, so every window
' used to be locked to one size. Anchors set in the designers now let the
' lists and panels follow the window edges; the two helpers here cover what an
' anchor cannot do on its own: holding a window to the size its layout was
' drawn for, and keeping a PowerPacks shape in step with the panel it is drawn
' on, since a shape is not a control and so has no Anchor of its own.
Public Module Responsive

    ' How a shape answers when the panel it is drawn on changes size.
    <Flags()>
    Public Enum Follows
        Fixed = 0
        Width = 1
        Height = 2
        Right = 4
        Down = 8
        Size = Width Or Height
    End Enum

    ' Keeps the window from shrinking below the size its layout was drawn for.
    ' Call it from the form's Load handler: by then the designer has applied
    ' the border style, so the frame is counted in.
    Public Sub Hold(window As Form)
        AppIcon.Apply(window)
        If window Is Nothing Then Return
        If Not window.TopLevel Then Return

        ' Never below the size this layout was drawn for, but never larger
        ' than the screen either: a window drawn for a wide monitor must
        ' still be movable and closable on a smaller one.
        Dim room As Rectangle = Screen.FromControl(window).WorkingArea
        window.MinimumSize = New Size(
            Math.Min(window.Width, room.Width),
            Math.Min(window.Height, room.Height))
    End Sub

    ' Keeps a drawn shape in step with its panel. Remembers the panel's size
    ' and the shape's place on it as they were designed, then re-applies the
    ' difference whenever the panel is resized.
    Public Sub Follow(target As Shape, how As Follows)
        If target Is Nothing OrElse how = Follows.Fixed Then Return

        Dim canvas As ShapeContainer = target.Parent
        If canvas Is Nothing Then Return

        Dim bounds As Rectangle = ShapeBounds(target)
        If bounds.IsEmpty Then Return

        Dim startWidth As Integer = canvas.Width
        Dim startHeight As Integer = canvas.Height

        AddHandler canvas.SizeChanged,
            Sub(sender As Object, e As EventArgs)
                Dim dx As Integer = canvas.Width - startWidth
                Dim dy As Integer = canvas.Height - startHeight
                Dim box As Rectangle = bounds

                If (how And Follows.Width) <> 0 Then box.Width = Math.Max(1, box.Width + dx)
                If (how And Follows.Height) <> 0 Then box.Height = Math.Max(1, box.Height + dy)
                If (how And Follows.Right) <> 0 Then box.X += dx
                If (how And Follows.Down) <> 0 Then box.Y += dy

                SetShapeBounds(target, box)
            End Sub
    End Sub

    ' Shape has no one Bounds property to read: a LineShape carries two end
    ' points, the rest carry a location and a size.
    Private Function ShapeBounds(target As Shape) As Rectangle
        Dim line As LineShape = TryCast(target, LineShape)
        If line IsNot Nothing Then
            Return New Rectangle(line.X1, line.Y1, line.X2 - line.X1, line.Y2 - line.Y1)
        End If

        Dim simple As SimpleShape = TryCast(target, SimpleShape)
        If simple IsNot Nothing Then
            Return New Rectangle(simple.Location, simple.Size)
        End If

        Return Rectangle.Empty
    End Function

    Private Sub SetShapeBounds(target As Shape, box As Rectangle)
        Dim line As LineShape = TryCast(target, LineShape)
        If line IsNot Nothing Then
            line.StartPoint = New Point(box.X, box.Y)
            line.EndPoint = New Point(box.X + box.Width, box.Y + box.Height)
            Return
        End If

        Dim simple As SimpleShape = TryCast(target, SimpleShape)
        If simple IsNot Nothing Then
            simple.Location = New Point(box.X, box.Y)
            simple.Size = New Size(box.Width, box.Height)
        End If
    End Sub


    ' Lets the last visible column of a list take the width the window gains,
    ' so a widened window does not leave an empty band past the last column.
    ' Hidden columns (the ones kept at zero width to carry a record's id) are
    ' left alone.
    Public Sub Fill(list As ListView)
        If list Is Nothing OrElse list.Columns.Count = 0 Then Return

        Dim last As Integer = -1
        For i As Integer = list.Columns.Count - 1 To 0 Step -1
            If list.Columns(i).Width > 0 Then
                last = i
                Exit For
            End If
        Next
        If last < 0 Then Return

        ' Measured on every resize, so a form that sets its own column
        ' widths while loading is still accounted for.
        AddHandler list.SizeChanged,
            Sub(sender As Object, e As EventArgs)
                Dim others As Integer = 0
                For i As Integer = 0 To list.Columns.Count - 1
                    If i <> last Then others += list.Columns(i).Width
                Next
                list.Columns(last).Width = Math.Max(40, list.ClientSize.Width - others)
            End Sub

    End Sub

End Module
