Imports System.Drawing
Imports System.Drawing.Drawing2D

Namespace UI
    ''' <summary>
    ''' Central colour palette + drawing helpers. Brand navy + gold on a clean, cool-neutral
    ''' canvas with white cards, soft lines and light grid chrome.
    ''' </summary>
    Public Module Theme
        ' ---------- Sidebar (deep navy) ----------
        Public ReadOnly SidebarBg As Color = Color.FromArgb(24, 25, 60)         ' deep navy
        Public ReadOnly SidebarBgDarker As Color = Color.FromArgb(17, 18, 46)   ' pressed
        Public ReadOnly NavHoverBg As Color = Color.FromArgb(36, 38, 82)        ' nav item hover
        Public ReadOnly NavActiveBg As Color = Color.FromArgb(48, 50, 100)      ' nav item selected
        Public ReadOnly SidebarDivider As Color = Color.FromArgb(46, 48, 92)
        ' Older cream-pill nav colours, kept so nothing that still references them breaks.
        Public ReadOnly SidebarItemBg As Color = Color.FromArgb(238, 236, 228)
        Public ReadOnly SidebarItemText As Color = Color.FromArgb(24, 25, 60)

        ' ---------- Accent (gold) ----------
        Public ReadOnly Accent As Color = Color.FromArgb(198, 160, 68)          ' gold
        Public ReadOnly AccentHover As Color = Color.FromArgb(212, 176, 88)     ' lighter gold
        Public ReadOnly AccentDeep As Color = Color.FromArgb(150, 116, 36)      ' pressed gold / gold text on white
        Public ReadOnly AccentSoft As Color = Color.FromArgb(250, 244, 226)     ' gold-tinted surface

        ' ---------- Surfaces ----------
        Public ReadOnly ContentBg As Color = Color.FromArgb(243, 244, 248)      ' page canvas
        Public ReadOnly CardBg As Color = Color.White                           ' card face
        Public ReadOnly CardBgAlt As Color = Color.FromArgb(247, 248, 251)      ' inset / tinted card
        Public ReadOnly SecondaryDark As Color = Color.FromArgb(24, 25, 60)     ' navy stat panel

        ' ---------- Text ----------
        Public ReadOnly TextDark As Color = Color.FromArgb(22, 24, 48)
        Public ReadOnly TextLight As Color = Color.FromArgb(248, 248, 252)
        ' ~5.6:1 on white and ~5.1:1 on the page canvas - above the 4.5:1 readability bar.
        Public ReadOnly TextMuted As Color = Color.FromArgb(96, 100, 120)
        Public ReadOnly TextOnNavy As Color = Color.FromArgb(178, 182, 212)     ' muted text on navy

        ' ---------- Lines ----------
        Public ReadOnly BorderColor As Color = Color.FromArgb(228, 230, 238)
        Public ReadOnly BorderStrong As Color = Color.FromArgb(206, 210, 222)

        ' ---------- Inputs ----------
        Public ReadOnly InputBg As Color = Color.White
        Public ReadOnly InputBgDisabled As Color = Color.FromArgb(244, 245, 249)
        Public ReadOnly InputBorder As Color = Color.FromArgb(206, 210, 224)
        Public ReadOnly InputBorderHover As Color = Color.FromArgb(150, 156, 184)

        ' ---------- Status ----------
        Public ReadOnly LowStockBg As Color = Color.FromArgb(253, 236, 220)     ' low-stock row
        Public ReadOnly LowStockText As Color = Color.FromArgb(158, 74, 20)
        Public ReadOnly DangerRed As Color = Color.FromArgb(204, 58, 54)        ' critical bar / sign out
        Public ReadOnly WarnAmber As Color = Color.FromArgb(214, 148, 46)       ' warning bar
        Public ReadOnly OkGreen As Color = Color.FromArgb(34, 140, 84)          ' healthy bar / stock in

        ' ---------- Rows ----------
        Public ReadOnly HoverRow As Color = Color.FromArgb(245, 246, 251)
        Public ReadOnly SelectedRow As Color = Color.FromArgb(232, 236, 250)    ' picked row (soft navy tint)
        Public ReadOnly Highlight As Color = Color.FromArgb(43, 45, 96)         ' navy accent (icons, list picks)
        Public ReadOnly GridHeaderBg As Color = Color.FromArgb(248, 249, 252)

        ' ---------- Chart series ----------
        Public ReadOnly ChartLine As Color = Color.FromArgb(43, 45, 96)
        Public ReadOnly ChartFill As Color = Color.FromArgb(38, 198, 160, 68)
        Public ReadOnly ChartGrid As Color = Color.FromArgb(232, 234, 241)
        Public ReadOnly ChartBar As Color = Color.FromArgb(58, 60, 118)

        ' ---------- Field validation ----------
        Public ReadOnly ErrorBg As Color = Color.FromArgb(253, 236, 234)

        ''' <summary>Pill colours for each stock level - strong text on a pale tint so both read clearly.</summary>
        Public Function StatusPill(s As Models.StockStatus) As Pill
            Select Case s
                Case Models.StockStatus.OutOfStock : Return New Pill(DangerRed, Color.White, s)
                Case Models.StockStatus.Critical : Return New Pill(Color.FromArgb(251, 222, 219), Color.FromArgb(160, 34, 30), s)
                Case Models.StockStatus.Low : Return New Pill(Color.FromArgb(253, 238, 208), Color.FromArgb(140, 80, 8), s)
                Case Models.StockStatus.High : Return New Pill(Color.FromArgb(224, 232, 250), Color.FromArgb(36, 58, 138), s)
                Case Models.StockStatus.NoLevel : Return New Pill(Color.FromArgb(234, 235, 241), Color.FromArgb(60, 62, 82), s)
                Case Else : Return New Pill(Color.FromArgb(220, 242, 228), Color.FromArgb(24, 104, 58), s)
            End Select
        End Function

        ''' <summary>Solid swatch colour for a stock level in charts and legends.</summary>
        Public Function StatusSwatch(s As Models.StockStatus) As Color
            Select Case s
                Case Models.StockStatus.OutOfStock : Return DangerRed
                Case Models.StockStatus.Critical : Return Color.FromArgb(230, 104, 74)
                Case Models.StockStatus.Low : Return WarnAmber
                Case Models.StockStatus.High : Return Color.FromArgb(70, 96, 178)
                Case Models.StockStatus.NoLevel : Return Color.FromArgb(160, 162, 178)
                Case Else : Return OkGreen
            End Select
        End Function

        ''' <summary>Colour for a stock level written as plain text on a light surface (never white).</summary>
        Public Function StatusText(s As Models.StockStatus) As Color
            If s = Models.StockStatus.OutOfStock Then Return DangerRed
            Return StatusPill(s).Fore
        End Function

        Public Function TypePill(type As String) As Pill
            If type = "Out" Then Return New Pill(Color.FromArgb(251, 222, 219), Color.FromArgb(160, 34, 30), 1)
            Return New Pill(Color.FromArgb(220, 242, 228), Color.FromArgb(24, 104, 58), 0)
        End Function

        Public Const FontName As String = "Segoe UI"

        Public Function AppFont(size As Single, Optional style As FontStyle = FontStyle.Regular) As Font
            Return New Font(FontName, size, style)
        End Function

        Public Function RoundedRect(bounds As Rectangle, radius As Integer) As GraphicsPath
            Dim path As New GraphicsPath()
            If radius <= 0 Then
                path.AddRectangle(bounds)
                path.CloseFigure()
                Return path
            End If
            Dim d = radius * 2
            If d > bounds.Width Then d = bounds.Width
            If d > bounds.Height Then d = bounds.Height
            If d <= 0 Then
                path.AddRectangle(bounds)
                path.CloseFigure()
                Return path
            End If
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90)
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90)
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90)
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90)
            path.CloseFigure()
            Return path
        End Function

        ''' <summary>Shifts a colour toward black (amount &lt; 0) or white (amount &gt; 0), 0..1.</summary>
        Public Function Shift(c As Color, amount As Single) As Color
            If amount >= 0 Then
                Return Color.FromArgb(c.A,
                    CInt(c.R + (255 - c.R) * amount),
                    CInt(c.G + (255 - c.G) * amount),
                    CInt(c.B + (255 - c.B) * amount))
            End If
            Dim k = 1.0F + amount
            Return Color.FromArgb(c.A, CInt(c.R * k), CInt(c.G * k), CInt(c.B * k))
        End Function

        ''' <summary>Navy or white, whichever reads better on the given fill.</summary>
        Public Function ReadableOn(fill As Color) As Color
            Dim lum = (0.299 * fill.R + 0.587 * fill.G + 0.114 * fill.B) / 255.0
            Return If(lum > 0.6, TextDark, Color.White)
        End Function

        ''' <summary>
        ''' The colour actually visible behind a control: walks up through transparent
        ''' parents, and uses a rounded card's face rather than its corner colour.
        ''' </summary>
        Public Function SurfaceBehind(c As Windows.Forms.Control) As Color
            While c IsNot Nothing
                Dim rp = TryCast(c, RoundedPanel)
                If rp IsNot Nothing Then Return rp.FillColor
                If c.BackColor.A = 255 Then Return c.BackColor
                c = c.Parent
            End While
            Return ContentBg
        End Function

        ''' <summary>Initials for an avatar badge, e.g. "Maria Santos" -> "MS".</summary>
        Public Function Initials(name As String) As String
            If String.IsNullOrWhiteSpace(name) Then Return "?"
            Dim parts = name.Trim().Split(New Char() {" "c}, StringSplitOptions.RemoveEmptyEntries)
            If parts.Length = 1 Then Return parts(0).Substring(0, Math.Min(2, parts(0).Length)).ToUpperInvariant()
            Return (parts(0).Substring(0, 1) & parts(parts.Length - 1).Substring(0, 1)).ToUpperInvariant()
        End Function
    End Module

    ''' <summary>Colours for a rounded status badge drawn inside a grid cell. Rank drives sorting.</summary>
    Public Class Pill
        Public ReadOnly Back As Color
        Public ReadOnly Fore As Color
        Public ReadOnly Rank As Integer

        Public Sub New(back As Color, fore As Color, rank As Integer)
            Me.Back = back
            Me.Fore = fore
            Me.Rank = rank
        End Sub
    End Class
End Namespace
