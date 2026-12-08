Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms

Namespace UI
    ''' <summary>
    ''' Sidebar navigation item on the navy rail with a line-art glyph. The active
    ''' screen gets a filled row, a gold indicator bar and a gold icon.
    ''' </summary>
    Public Class NavButton
        Inherits Button

        Private _active As Boolean
        Private _hover As Boolean
        Private _glyph As String = ""

        Public Property Active As Boolean
            Get
                Return _active
            End Get
            Set(value As Boolean)
                _active = value
                Invalidate()
            End Set
        End Property

        ''' <summary>Which line-art icon to draw: Dashboard, Stock, Supplies, Reports, Settings, Exit.</summary>
        Public Property Glyph As String
            Get
                Return _glyph
            End Get
            Set(value As String)
                _glyph = value
                Invalidate()
            End Set
        End Property

        ''' <summary>Styles the button as a destructive action (Log Out).</summary>
        Public Property Danger As Boolean
            Get
                Return _danger
            End Get
            Set(value As Boolean)
                _danger = value
                Invalidate()
            End Set
        End Property
        Private _danger As Boolean

        ''' <summary>Small keyboard hint drawn on the right, e.g. "Ctrl+1".</summary>
        Public Property ShortcutHint As String = ""

        Public Sub New()
            SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                     ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            FlatStyle = FlatStyle.Flat
            FlatAppearance.BorderSize = 0
            BackColor = Theme.SidebarBg
            ForeColor = Theme.TextOnNavy
            Font = Theme.AppFont(10.5F)
            Cursor = Cursors.Hand
            Height = 46
        End Sub

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            MyBase.OnMouseEnter(e)
            _hover = True : Invalidate()
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MyBase.OnMouseLeave(e)
            _hover = False : Invalidate()
        End Sub

        Protected Overrides Sub OnGotFocus(e As EventArgs)
            MyBase.OnGotFocus(e)
            Invalidate()
        End Sub

        Protected Overrides Sub OnLostFocus(e As EventArgs)
            MyBase.OnLostFocus(e)
            Invalidate()
        End Sub

        ''' <summary>
        ''' Modern rail item: no fill at rest, a soft lighter-navy fill on hover, and for the
        ''' current screen a filled row with a gold indicator bar, gold icon and white text.
        ''' </summary>
        Protected Overrides Sub OnPaint(pe As PaintEventArgs)
            Dim g = pe.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.Clear(Theme.SidebarBg)

            Dim rect = New Rectangle(12, 3, Width - 24, Height - 6)
            If rect.Width <= 0 OrElse rect.Height <= 0 Then Return

            If _danger Then
                PaintDanger(g, rect)
                Return
            End If

            Dim fore As Color
            Dim iconColor As Color
            Dim fill As Color = Color.Empty
            If _active Then
                fill = Theme.NavActiveBg
                fore = Color.White
                iconColor = Theme.Accent
            ElseIf _hover Then
                fill = Theme.NavHoverBg
                fore = Color.White
                iconColor = Color.White
            Else
                fore = Theme.TextOnNavy
                iconColor = Theme.TextOnNavy
            End If

            If Not fill.IsEmpty Then
                Using path = Theme.RoundedRect(rect, 10)
                    Using b As New SolidBrush(fill)
                        g.FillPath(b, path)
                    End Using
                End Using
            End If
            If _active Then
                ' Gold indicator bar hugging the left edge of the selected row.
                Using path = Theme.RoundedRect(New Rectangle(rect.X, rect.Y + 11, 4, rect.Height - 22), 2)
                    Using b As New SolidBrush(Theme.Accent)
                        g.FillPath(b, path)
                    End Using
                End Using
            End If
            If Focused AndAlso ShowFocusCues Then
                Using path = Theme.RoundedRect(Rectangle.Inflate(rect, -1, -1), 9)
                    Using p As New Pen(Color.FromArgb(160, Theme.Accent), 1.4F)
                        g.DrawPath(p, path)
                    End Using
                End Using
            End If

            DrawGlyph(g, _glyph, rect.X + 16, rect.Y + (rect.Height \ 2) - 9, iconColor)

            Dim hintW = 0
            If Not String.IsNullOrEmpty(ShortcutHint) AndAlso (_hover OrElse _active) Then
                Using f = Theme.AppFont(8.0F)
                    hintW = TextRenderer.MeasureText(ShortcutHint, f).Width + 6
                    TextRenderer.DrawText(g, ShortcutHint, f, New Rectangle(rect.Right - hintW - 8, rect.Y, hintW, rect.Height),
                                          Color.FromArgb(150, 154, 190), TextFormatFlags.Right Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPrefix)
                End Using
            End If

            Using f = Theme.AppFont(10.5F, If(_active, FontStyle.Bold, FontStyle.Regular))
                Dim txtRect = New Rectangle(rect.X + 46, rect.Y, rect.Width - 50 - hintW, rect.Height)
                TextRenderer.DrawText(g, Text, f, txtRect, fore,
                                      TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
            End Using
        End Sub

        ''' <summary>Destructive style: soft red text at rest, a solid red row on hover.</summary>
        Private Sub PaintDanger(g As Graphics, rect As Rectangle)
            Dim fore = If(_hover, Color.White, Color.FromArgb(244, 150, 146))
            If _hover Then
                Using path = Theme.RoundedRect(rect, 10)
                    Using b As New SolidBrush(Theme.DangerRed)
                        g.FillPath(b, path)
                    End Using
                End Using
            End If

            DrawGlyph(g, "Exit", rect.X + 16, rect.Y + (rect.Height \ 2) - 9, fore)

            Dim txtRect = New Rectangle(rect.X + 46, rect.Y, rect.Width - 50, rect.Height)
            TextRenderer.DrawText(g, Text, Font, txtRect, fore,
                                  TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
        End Sub

        ''' <summary>18x18 line-art icons drawn with GDI+ so no icon font or image asset is needed.</summary>
        Private Sub DrawGlyph(g As Graphics, kind As String, x As Integer, y As Integer, c As Color)
            Using p As New Pen(c, 1.7F)
                p.StartCap = LineCap.Round
                p.EndCap = LineCap.Round
                p.LineJoin = LineJoin.Round

                Select Case kind
                    Case "Dashboard"
                        ' four panes
                        g.DrawRectangle(p, x, y, 7, 7)
                        g.DrawRectangle(p, x + 11, y, 7, 7)
                        g.DrawRectangle(p, x, y + 11, 7, 7)
                        g.DrawRectangle(p, x + 11, y + 11, 7, 7)

                    Case "Stock"
                        ' in / out arrows
                        g.DrawLine(p, x + 1, y + 5, x + 15, y + 5)
                        g.DrawLine(p, x + 11, y + 1, x + 15, y + 5)
                        g.DrawLine(p, x + 11, y + 9, x + 15, y + 5)
                        g.DrawLine(p, x + 17, y + 13, x + 3, y + 13)
                        g.DrawLine(p, x + 7, y + 9, x + 3, y + 13)
                        g.DrawLine(p, x + 7, y + 17, x + 3, y + 13)

                    Case "Supplies"
                        ' carton
                        g.DrawLine(p, x + 1, y + 5, x + 9, y + 1)
                        g.DrawLine(p, x + 9, y + 1, x + 17, y + 5)
                        g.DrawLine(p, x + 17, y + 5, x + 17, y + 14)
                        g.DrawLine(p, x + 17, y + 14, x + 9, y + 18)
                        g.DrawLine(p, x + 9, y + 18, x + 1, y + 14)
                        g.DrawLine(p, x + 1, y + 14, x + 1, y + 5)
                        g.DrawLine(p, x + 1, y + 5, x + 9, y + 9)
                        g.DrawLine(p, x + 17, y + 5, x + 9, y + 9)
                        g.DrawLine(p, x + 9, y + 9, x + 9, y + 18)

                    Case "Reports"
                        ' bar chart
                        g.DrawLine(p, x + 1, y + 17, x + 17, y + 17)
                        g.DrawLine(p, x + 4, y + 17, x + 4, y + 10)
                        g.DrawLine(p, x + 9, y + 17, x + 9, y + 4)
                        g.DrawLine(p, x + 14, y + 17, x + 14, y + 8)

                    Case "Settings"
                        ' gear: ring, hub and eight teeth
                        Dim cx = x + 9.0F, cy = y + 9.0F
                        g.DrawEllipse(p, cx - 5.5F, cy - 5.5F, 11.0F, 11.0F)
                        g.DrawEllipse(p, cx - 2.0F, cy - 2.0F, 4.0F, 4.0F)
                        For k = 0 To 7
                            Dim a = k * Math.PI / 4
                            g.DrawLine(p, CSng(cx + Math.Cos(a) * 5.5), CSng(cy + Math.Sin(a) * 5.5),
                                          CSng(cx + Math.Cos(a) * 8.5), CSng(cy + Math.Sin(a) * 8.5))
                        Next

                    Case "Exit"
                        g.DrawLine(p, x + 1, y + 1, x + 8, y + 1)
                        g.DrawLine(p, x + 1, y + 1, x + 1, y + 17)
                        g.DrawLine(p, x + 1, y + 17, x + 8, y + 17)
                        g.DrawLine(p, x + 6, y + 9, x + 17, y + 9)
                        g.DrawLine(p, x + 13, y + 5, x + 17, y + 9)
                        g.DrawLine(p, x + 13, y + 13, x + 17, y + 9)
                End Select
            End Using
        End Sub
    End Class
End Namespace
