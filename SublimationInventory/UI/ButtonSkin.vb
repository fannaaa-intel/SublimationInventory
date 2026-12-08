Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Runtime.CompilerServices
Imports System.Windows.Forms

Namespace UI
    Public Enum ButtonKind
        ''' <summary>Gold fill, navy text - the main action on a screen.</summary>
        Primary
        ''' <summary>Navy fill, white text - a strong action beside a gold one.</summary>
        Navy
        ''' <summary>White face with an outline - cancel, reset, export.</summary>
        Secondary
        ''' <summary>Red fill - destructive actions.</summary>
        Danger
        ''' <summary>Caller supplies face / text / border colours (chips, modal accents).</summary>
        Custom
    End Enum

    ''' <summary>
    ''' Gives a standard WinForms Button a modern look - rounded corners, hover and
    ''' pressed states, a keyboard focus ring and a muted disabled state - without
    ''' changing its class, so existing click handlers, DialogResult, AcceptButton and
    ''' tests keep working. Applied automatically by the UiHelpers.Style*Button helpers.
    ''' </summary>
    Public Module ButtonSkin

        Private Class SkinState
            Public Kind As ButtonKind
            Public Face As Color
            Public Fore As Color
            Public Border As Color
            Public Radius As Integer = 8
            Public Hover As Boolean
            Public Down As Boolean
        End Class

        Private ReadOnly _states As New ConditionalWeakTable(Of Button, SkinState)()

        Public Sub Apply(btn As Button, kind As ButtonKind,
                         Optional face As Color = Nothing, Optional fore As Color = Nothing,
                         Optional border As Color = Nothing, Optional radius As Integer = 8)
            Dim st As SkinState = Nothing
            Dim isNew = Not _states.TryGetValue(btn, st)
            If isNew Then
                st = New SkinState()
                _states.Add(btn, st)
            End If
            st.Kind = kind
            st.Face = face
            st.Fore = fore
            st.Border = border
            st.Radius = radius

            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderSize = 0
            btn.Cursor = Cursors.Hand
            If isNew Then
                AddHandler btn.MouseEnter, Sub()
                                               st.Hover = True
                                               btn.Invalidate()
                                           End Sub
                AddHandler btn.MouseLeave, Sub()
                                               st.Hover = False
                                               st.Down = False
                                               btn.Invalidate()
                                           End Sub
                AddHandler btn.MouseDown, Sub(s, e)
                                              If e.Button = MouseButtons.Left Then
                                                  st.Down = True
                                                  btn.Invalidate()
                                              End If
                                          End Sub
                AddHandler btn.MouseUp, Sub()
                                            st.Down = False
                                            btn.Invalidate()
                                        End Sub
                AddHandler btn.EnabledChanged, Sub() btn.Invalidate()
                AddHandler btn.GotFocus, Sub() btn.Invalidate()
                AddHandler btn.LostFocus, Sub() btn.Invalidate()
                AddHandler btn.Paint, Sub(s, e) PaintButton(btn, st, e.Graphics)
            End If
            btn.Invalidate()
        End Sub

        Private Sub Colors(btn As Button, st As SkinState, ByRef face As Color, ByRef fore As Color, ByRef border As Color)
            border = Color.Empty
            Select Case st.Kind
                Case ButtonKind.Primary
                    face = If(st.Down, Theme.AccentDeep, If(st.Hover, Theme.AccentHover, Theme.Accent))
                    fore = Theme.SidebarBg
                Case ButtonKind.Navy
                    face = If(st.Down, Theme.SidebarBgDarker, If(st.Hover, Theme.Shift(Theme.SidebarBg, 0.14F), Theme.SidebarBg))
                    fore = Color.White
                Case ButtonKind.Danger
                    face = If(st.Down, Theme.Shift(Theme.DangerRed, -0.18F), If(st.Hover, Theme.Shift(Theme.DangerRed, -0.08F), Theme.DangerRed))
                    fore = Color.White
                Case ButtonKind.Secondary
                    face = If(st.Down, Color.FromArgb(232, 234, 242), If(st.Hover, Color.FromArgb(242, 243, 248), Theme.CardBg))
                    fore = Theme.TextDark
                    border = If(st.Hover, Theme.InputBorderHover, Theme.BorderStrong)
                Case Else
                    Dim baseFace = If(st.Face.IsEmpty, Theme.Accent, st.Face)
                    face = If(st.Down, Theme.Shift(baseFace, -0.12F), If(st.Hover, Theme.Shift(baseFace, -0.05F), baseFace))
                    fore = If(st.Fore.IsEmpty, Theme.ReadableOn(baseFace), st.Fore)
                    border = st.Border
            End Select
            If Not btn.Enabled Then
                face = Color.FromArgb(232, 234, 240)
                fore = Color.FromArgb(150, 154, 172)
                border = Color.Empty
            End If
        End Sub

        Private Sub PaintButton(btn As Button, st As SkinState, g As Graphics)
            Dim face, fore, border As Color
            Colors(btn, st, face, fore, border)

            g.Clear(Theme.SurfaceBehind(btn.Parent))
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim r = New Rectangle(0, 0, btn.Width - 1, btn.Height - 1)
            If r.Width <= 2 OrElse r.Height <= 2 Then Return
            Dim radius = Math.Min(st.Radius, r.Height \ 2)

            Using path = Theme.RoundedRect(r, radius)
                Using b As New SolidBrush(face)
                    g.FillPath(b, path)
                End Using
                If Not border.IsEmpty Then
                    Using p As New Pen(border, 1.2F)
                        g.DrawPath(p, path)
                    End Using
                End If
            End Using

            ' Keyboard focus ring (only when the user is navigating with the keyboard).
            If btn.Focused AndAlso Not st.Hover AndAlso btn.Enabled Then
                Dim ring = Rectangle.Inflate(r, -3, -3)
                Using path = Theme.RoundedRect(ring, Math.Max(2, radius - 3))
                    Using p As New Pen(Color.FromArgb(150, fore), 1.4F) With {.DashStyle = DashStyle.Solid}
                        g.DrawPath(p, path)
                    End Using
                End Using
            End If

            Dim flags = TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or
                        TextFormatFlags.SingleLine Or TextFormatFlags.EndEllipsis
            If Not btn.UseMnemonic Then flags = flags Or TextFormatFlags.NoPrefix
            Dim textRect = New Rectangle(r.X + 6, r.Y + If(st.Down, 1, 0), r.Width - 12, r.Height)
            TextRenderer.DrawText(g, btn.Text, btn.Font, textRect, fore, flags)
        End Sub
    End Module
End Namespace
