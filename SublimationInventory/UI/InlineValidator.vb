Imports System.Drawing
Imports System.Windows.Forms

Namespace UI
    ''' <summary>
    ''' Shows validation problems next to the field they belong to - a red border
    ''' around the control and a short message underneath - instead of a message box.
    ''' An error clears itself as soon as the user edits that field.
    ''' </summary>
    Public Class InlineValidator

        Private ReadOnly _errors As New Dictionary(Of Control, Label)()
        Private ReadOnly _hooked As New HashSet(Of Control)()
        Private ReadOnly _hookedParents As New HashSet(Of Control)()
        Private ReadOnly _order As New List(Of Control)()

        Public ReadOnly Property HasErrors As Boolean
            Get
                Return _errors.Count > 0
            End Get
        End Property

        Public ReadOnly Property ErrorCount As Integer
            Get
                Return _errors.Count
            End Get
        End Property

        ''' <summary>The message shown under a control, or "" - used by the regression tests.</summary>
        Public Function GetError(c As Control) As String
            Dim l As Label = Nothing
            Return If(_errors.TryGetValue(c, l), l.Text, "")
        End Function

        Public Sub SetError(c As Control, message As String)
            ClearError(c)
            ' A wrapped input reports on its FieldBox: the field turns red and the message sits under it.
            Dim host = FieldBox.HostOf(c)
            Dim target As Control = If(host, c)
            Dim parent = target.Parent
            If parent Is Nothing Then Return

            Dim lbl As New Label With {.Text = message, .ForeColor = Theme.DangerRed, .Font = Theme.AppFont(8.75F, FontStyle.Bold),
                                       .AutoSize = True, .BackColor = Color.Transparent,
                                       .Location = New Point(target.Left + If(host IsNot Nothing, 4, 0), target.Bottom + If(host IsNot Nothing, 1, 3)),
                                       .Anchor = AnchorStyles.Top Or AnchorStyles.Left}
            parent.Controls.Add(lbl)
            lbl.BringToFront()
            _errors(c) = lbl
            _order.Add(c)
            If host IsNot Nothing Then
                host.HasError = True
            Else
                HookParent(parent)
            End If
            HookClear(c)
            parent.Invalidate()
        End Sub

        Public Sub ClearError(c As Control)
            Dim l As Label = Nothing
            If Not _errors.TryGetValue(c, l) Then Return
            _errors.Remove(c)
            _order.Remove(c)
            l.Parent?.Controls.Remove(l)
            l.Dispose()
            Dim host = FieldBox.HostOf(c)
            If host IsNot Nothing Then host.HasError = False
            c.Parent?.Invalidate()
        End Sub

        Public Sub ClearAll()
            For Each c In _errors.Keys.ToList()
                ClearError(c)
            Next
        End Sub

        ''' <summary>Moves the caret to the first field with a problem.</summary>
        Public Sub FocusFirst()
            If _order.Count > 0 AndAlso _order(0).CanFocus Then _order(0).Focus()
        End Sub

        ''' <summary>
        ''' The red border is painted on the parent, just outside the field, so it can
        ''' never cover the field itself (an overlapping panel depends on z-order).
        ''' </summary>
        Private Sub HookParent(parent As Control)
            If Not _hookedParents.Add(parent) Then Return
            AddHandler parent.Paint, Sub(s, e)
                                         Using p As New Pen(Theme.DangerRed, 2.0F)
                                             For Each c In _errors.Keys
                                                 If c.Parent Is parent AndAlso c.Visible AndAlso FieldBox.HostOf(c) Is Nothing Then
                                                     Dim r = Rectangle.Inflate(c.Bounds, 2, 2)
                                                     e.Graphics.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1)
                                                 End If
                                             Next
                                         End Using
                                     End Sub
        End Sub

        Private Sub HookClear(c As Control)
            If Not _hooked.Add(c) Then Return
            Dim clear As EventHandler = Sub(s, e) ClearError(c)
            AddHandler c.TextChanged, clear
            Dim cb = TryCast(c, ComboBox)
            If cb IsNot Nothing Then AddHandler cb.SelectedIndexChanged, clear
            Dim nud = TryCast(c, NumericUpDown)
            If nud IsNot Nothing Then AddHandler nud.ValueChanged, clear
        End Sub
    End Class
End Namespace
