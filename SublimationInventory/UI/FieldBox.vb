Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Namespace UI
    ''' <summary>
    ''' Modern input chrome around one standard input control (TextBox, ComboBox,
    ''' NumericUpDown or DateTimePicker): a 40px rounded field with a hover state,
    ''' a gold focus ring, a red error state, an optional leading icon and placeholder
    ''' text. The inner control is the real input - events, data binding, validation
    ''' and tests keep working on it unchanged. Use <see cref="Wrap"/> on a control
    ''' that is already placed; the field takes over its position, width and anchor.
    ''' </summary>
    Public Class FieldBox
        Inherits Panel

        Public Const FieldHeight As Integer = 40
        Private Const Radius As Integer = 8
        Private Const ChevronZone As Integer = 30
        Private Const IconFontName As String = "Segoe MDL2 Assets"

        Private _inner As Control
        Private _clip As Panel
        Private _glyph As Char
        Private _focused, _hover, _hasError As Boolean

        ''' <summary>Search icon (Segoe MDL2 Assets).</summary>
        Public Shared ReadOnly GlyphSearch As Char = ChrW(&HE721)
        Public Shared ReadOnly GlyphUser As Char = ChrW(&HE77B)
        Public Shared ReadOnly GlyphLock As Char = ChrW(&HE72E)
        Public Shared ReadOnly GlyphBox As Char = ChrW(&HE7B8)
        Public Shared ReadOnly GlyphCalendar As Char = ChrW(&HE787)
        Public Shared ReadOnly GlyphNote As Char = ChrW(&HE70B)
        Public Shared ReadOnly GlyphTag As Char = ChrW(&HE8EC)
        Public Shared ReadOnly GlyphTruck As Char = ChrW(&HE806)

        Private Shared ReadOnly _iconFont As Boolean = IconFontInstalled()

        Private Shared Function IconFontInstalled() As Boolean
            Using fonts As New System.Drawing.Text.InstalledFontCollection()
                Return fonts.Families.Any(Function(f) f.Name = IconFontName)
            End Using
        End Function

        <DllImport("user32.dll", CharSet:=CharSet.Unicode)>
        Private Shared Function SendMessage(hWnd As IntPtr, msg As Integer, wParam As IntPtr, lParam As String) As IntPtr
        End Function
        Private Const EM_SETCUEBANNER As Integer = &H1501
        Private Const CB_SETCUEBANNER As Integer = &H1703

        Public ReadOnly Property Inner As Control
            Get
                Return _inner
            End Get
        End Property

        ''' <summary>Red outline for a validation problem (set by InlineValidator).</summary>
        Public Property HasError As Boolean
            Get
                Return _hasError
            End Get
            Set(value As Boolean)
                If _hasError = value Then Return
                _hasError = value
                Invalidate()
            End Set
        End Property

        Private ReadOnly Property IsDropDown As Boolean
            Get
                Return TypeOf _inner Is ComboBox
            End Get
        End Property

        Public Sub New(Optional glyph As Char = Nothing)
            SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                     ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            _glyph = glyph
            Height = FieldHeight
            Cursor = Cursors.IBeam
        End Sub

        ''' <summary>The FieldBox around a control, or Nothing if it is not wrapped.</summary>
        Public Shared Function HostOf(c As Control) As FieldBox
            Dim p = If(c Is Nothing, Nothing, c.Parent)
            While p IsNot Nothing
                Dim fb = TryCast(p, FieldBox)
                If fb IsNot Nothing Then Return fb
                If TypeOf p Is Form OrElse TypeOf p Is UserControl Then Exit While
                p = p.Parent
            End While
            Return Nothing
        End Function

        ''' <summary>
        ''' Replaces an already-placed input with a FieldBox in the same spot (same
        ''' location, width, anchor, margin, tab order and table cell) and moves the
        ''' input inside it. Returns the FieldBox; the input stays the control to use.
        ''' </summary>
        Public Shared Function Wrap(c As Control, Optional glyph As Char = Nothing, Optional placeholder As String = Nothing) As FieldBox
            Dim existing = HostOf(c)
            If existing IsNot Nothing Then Return existing

            Dim parent = c.Parent
            Dim fb As New FieldBox(glyph) With {
                .Location = c.Location, .Width = c.Width, .Anchor = c.Anchor,
                .Margin = c.Margin, .TabIndex = c.TabIndex}
            If parent IsNot Nothing Then
                fb.BackColor = Theme.SurfaceBehind(parent)
                Dim tlp = TryCast(parent, TableLayoutPanel)
                If tlp IsNot Nothing Then
                    Dim pos = tlp.GetCellPosition(c)
                    parent.Controls.Remove(c)
                    tlp.Controls.Add(fb, pos.Column, pos.Row)
                Else
                    Dim idx = parent.Controls.GetChildIndex(c)
                    parent.Controls.Remove(c)
                    parent.Controls.Add(fb)
                    parent.Controls.SetChildIndex(fb, idx)
                End If
            End If
            fb.Host(c)
            If Not String.IsNullOrEmpty(placeholder) Then fb.SetPlaceholder(placeholder)
            Return fb
        End Function

        Private Sub Host(c As Control)
            _inner = c
            c.Anchor = AnchorStyles.Top Or AnchorStyles.Left
            c.Dock = DockStyle.None
            c.Margin = New Padding(0)
            c.Visible = True
            c.BackColor = Theme.InputBg

            Dim tb = TryCast(c, TextBox)
            If tb IsNot Nothing Then tb.BorderStyle = BorderStyle.None
            Dim nud = TryCast(c, NumericUpDown)
            If nud IsNot Nothing Then
                nud.BorderStyle = BorderStyle.None
                ' Typing replaces the value instead of appending to "1".
                AddHandler nud.Enter, Sub() BeginInvoke(New Action(Sub() nud.Select(0, nud.Text.Length)))
            End If
            Dim cb = TryCast(c, ComboBox)
            If cb IsNot Nothing Then
                cb.FlatStyle = FlatStyle.Flat
                If cb.DropDownStyle = ComboBoxStyle.DropDownList AndAlso cb.DrawMode = DrawMode.Normal Then
                    ' Own drawing: no blue selection block in the field, soft highlight in the list.
                    cb.DrawMode = DrawMode.OwnerDrawFixed
                    cb.ItemHeight = 24
                    AddHandler cb.DrawItem, AddressOf DrawComboItem
                End If
            End If

            ' Combo / date pickers draw their own border and button; a clip panel hides them.
            If TypeOf c Is ComboBox OrElse TypeOf c Is DateTimePicker Then
                _clip = New Panel With {.BackColor = Theme.InputBg}
                _clip.Controls.Add(c)
                Controls.Add(_clip)
                AddHandler _clip.MouseDown, Sub(s, e) OnMouseDown(e)
                AddHandler _clip.MouseEnter, Sub() SetHover(True)
            Else
                Controls.Add(c)
            End If

            AddHandler c.Enter, Sub()
                                    _focused = True
                                    Invalidate()
                                End Sub
            AddHandler c.Leave, Sub()
                                    _focused = False
                                    Invalidate()
                                End Sub
            AddHandler c.MouseEnter, Sub() SetHover(True)
            AddHandler c.MouseLeave, Sub() CheckHover()
            AddHandler c.EnabledChanged, Sub()
                                             c.BackColor = If(c.Enabled, Theme.InputBg, Theme.InputBgDisabled)
                                             If _clip IsNot Nothing Then _clip.BackColor = c.BackColor
                                             Invalidate()
                                         End Sub
            AddHandler c.FontChanged, Sub() LayoutInner()
            LayoutInner()
        End Sub

        ''' <summary>Grey hint shown while the field is empty.</summary>
        Public Sub SetPlaceholder(text As String)
            Dim apply As Action =
                Sub()
                    If TypeOf _inner Is TextBox Then
                        SendMessage(_inner.Handle, EM_SETCUEBANNER, New IntPtr(1), text)
                    ElseIf TypeOf _inner Is ComboBox AndAlso DirectCast(_inner, ComboBox).DropDownStyle = ComboBoxStyle.DropDown Then
                        SendMessage(_inner.Handle, CB_SETCUEBANNER, IntPtr.Zero, text)
                    End If
                End Sub
            If _inner.IsHandleCreated Then apply()
            AddHandler _inner.HandleCreated, Sub() apply()
        End Sub

        Private ReadOnly Property LeftPad As Integer
            Get
                Return If(_glyph = Nothing, 12, 38)
            End Get
        End Property

        Private Sub LayoutInner()
            If _inner Is Nothing Then Return
            Dim w = Width
            If TypeOf _inner Is ComboBox Then
                Dim cb = DirectCast(_inner, ComboBox)
                ' Hide the combo's own border (2px) and drop-down button behind the clip;
                ' the field paints its own chevron in the zone on the right.
                Dim btnW = SystemInformation.VerticalScrollBarWidth + 4
                Dim clipX = LeftPad - 4
                Dim clipW = Math.Max(10, w - clipX - ChevronZone)
                ' Trim just 2px top and bottom (the flat border); more cuts off descenders.
                Dim clipH = Math.Max(10, cb.Height - 4)
                _clip.Bounds = New Rectangle(clipX, (FieldHeight - clipH) \ 2, clipW, clipH)
                cb.Location = New Point(-2, -2)
                cb.Width = clipW + 2 + btnW
            ElseIf TypeOf _inner Is DateTimePicker Then
                Dim dtp = DirectCast(_inner, DateTimePicker)
                Dim clipX = LeftPad - 4
                Dim clipW = Math.Max(10, w - clipX - 6)
                Dim clipH = Math.Max(10, dtp.Height - 4)
                _clip.Bounds = New Rectangle(clipX, (FieldHeight - clipH) \ 2, clipW, clipH)
                dtp.Location = New Point(-2, -2)
                dtp.Width = clipW + 4
            Else
                Dim rightPad = If(TypeOf _inner Is NumericUpDown, 6, 12)
                _inner.Width = Math.Max(10, w - LeftPad - rightPad)
                _inner.Location = New Point(LeftPad, Math.Max(0, (FieldHeight - _inner.Height) \ 2))
            End If
        End Sub

        Protected Overrides Sub OnResize(e As EventArgs)
            MyBase.OnResize(e)
            If Height <> FieldHeight Then Height = FieldHeight
            LayoutInner()
        End Sub

        Protected Overrides Sub OnMouseDown(e As MouseEventArgs)
            MyBase.OnMouseDown(e)
            If _inner Is Nothing OrElse Not _inner.Enabled Then Return
            _inner.Focus()
            Dim cb = TryCast(_inner, ComboBox)
            If cb IsNot Nothing AndAlso (cb.DropDownStyle = ComboBoxStyle.DropDownList OrElse e.X >= Width - ChevronZone - 4) Then
                cb.DroppedDown = True
            End If
        End Sub

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            MyBase.OnMouseEnter(e)
            SetHover(True)
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MyBase.OnMouseLeave(e)
            CheckHover()
        End Sub

        Private Sub SetHover(value As Boolean)
            If _hover = value Then Return
            _hover = value
            Invalidate()
        End Sub

        ''' <summary>Leaving the inner control into the field's own padding is still "hover".</summary>
        Private Sub CheckHover()
            SetHover(ClientRectangle.Contains(PointToClient(MousePosition)))
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.Clear(BackColor)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim enabled = _inner Is Nothing OrElse _inner.Enabled

            Dim outer = New Rectangle(0, 0, Width - 1, Height - 1)
            Dim face = New Rectangle(2, 2, Width - 5, Height - 5)
            If face.Width <= 0 Then Return

            ' Soft glow ring outside the border while focused (or in error).
            If enabled AndAlso (_focused OrElse _hasError) Then
                Dim glow = If(_hasError, Color.FromArgb(55, Theme.DangerRed), Color.FromArgb(70, Theme.Accent))
                Using path = Theme.RoundedRect(outer, Radius + 2)
                    Using p As New Pen(glow, 3.0F)
                        g.DrawPath(p, path)
                    End Using
                End Using
            End If

            Using path = Theme.RoundedRect(face, Radius)
                Using b As New SolidBrush(If(enabled, Theme.InputBg, Theme.InputBgDisabled))
                    g.FillPath(b, path)
                End Using
                Dim borderColor As Color
                Dim width = 1.2F
                If _hasError Then
                    borderColor = Theme.DangerRed : width = 1.6F
                ElseIf _focused AndAlso enabled Then
                    borderColor = Theme.Accent : width = 1.6F
                ElseIf _hover AndAlso enabled Then
                    borderColor = Theme.InputBorderHover
                Else
                    borderColor = Theme.InputBorder
                End If
                Using p As New Pen(borderColor, width)
                    g.DrawPath(p, path)
                End Using
            End Using

            Dim iconColor = If(_hasError, Theme.DangerRed, If(_focused, Theme.AccentDeep, Theme.TextMuted))
            If _glyph <> Nothing AndAlso _iconFont Then
                Using f As New Font(IconFontName, 11.0F)
                    TextRenderer.DrawText(g, _glyph.ToString(), f, New Rectangle(8, 0, 26, Height), iconColor,
                                          TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
                End Using
            End If

            If IsDropDown Then
                ' Chevron
                Dim cx = Width - ChevronZone \ 2 - 3
                Dim cy = Height \ 2
                Using p As New Pen(If(enabled, iconColor, Theme.BorderStrong), 1.6F)
                    p.StartCap = LineCap.Round : p.EndCap = LineCap.Round : p.LineJoin = LineJoin.Round
                    g.DrawLines(p, New PointF() {New PointF(cx - 4.5F, cy - 2), New PointF(cx, cy + 2.5F), New PointF(cx + 4.5F, cy - 2)})
                End Using
            End If
            MyBase.OnPaint(e)
        End Sub

        Private Sub DrawComboItem(sender As Object, e As DrawItemEventArgs)
            Dim cmb = DirectCast(sender, ComboBox)
            Dim inEdit = (e.State And DrawItemState.ComboBoxEdit) = DrawItemState.ComboBoxEdit
            Dim selected = Not inEdit AndAlso (e.State And DrawItemState.Selected) = DrawItemState.Selected
            Dim back = If(selected, Theme.SelectedRow, cmb.BackColor)
            Using b As New SolidBrush(back)
                e.Graphics.FillRectangle(b, e.Bounds)
            End Using
            If e.Index < 0 Then Return
            Dim text = cmb.GetItemText(cmb.Items(e.Index))
            Dim fore = If(cmb.Enabled, If(selected, Theme.Highlight, Theme.TextDark), Theme.TextMuted)
            Dim rect = New Rectangle(e.Bounds.X + If(inEdit, 2, 8), e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height)
            Using f = If(selected, New Font(cmb.Font, FontStyle.Bold), CType(cmb.Font.Clone(), Font))
                TextRenderer.DrawText(e.Graphics, text, f, rect, fore,
                                      TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
            End Using
        End Sub
    End Class
End Namespace
