Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SublimationInventory.Data
Imports SublimationInventory.Models
Imports SublimationInventory.Services
Imports SublimationInventory.UI

Namespace Forms
    ''' <summary>
    ''' Overview screen. Every chart and table carries
    ''' a plain title, a one-line description, axis titles and a legend,
    ''' so each one can be read - and referenced - on its own.
    ''' </summary>
    Public Class DashboardControl
        Inherits UserControl

        Private grid As DataGridView
        Private chartPanel As Panel
        Private movement As List(Of MovementDay)
        Private stock As List(Of ItemStock)
        Private statusCounts As List(Of KeyValuePair(Of StockStatus, Integer))
        Private categories As List(Of KeyValuePair(Of String, Integer))
        Private topValue As List(Of ItemStock)
        Private lblFig3Title, lblFig3Sub As Label
        Private fig3Body As Panel
        Private fig3ByValue As Boolean
        Private lnkByCategory, lnkByValue As LinkLabel
        Private ReadOnly chartTip As New ToolTip() With {.InitialDelay = 150, .ReshowDelay = 50}
        Private hoverIndex As Integer = -1

        ''' <summary>How many days Figure 1 covers - widened automatically when recent days are empty.</summary>
        Private chartDays As Integer = 7

        Private Shared ReadOnly StatusOrder As StockStatus() = {
            StockStatus.OutOfStock, StockStatus.Critical, StockStatus.Low,
            StockStatus.Normal, StockStatus.High, StockStatus.NoLevel}

        Public Sub New()
            Me.BackColor = Theme.ContentBg
            Me.Padding = New Padding(28, 18, 28, 22)
            stock = InventoryService.GetItemsWithStock()
            Build()
        End Sub

        Protected Overrides Sub Dispose(disposing As Boolean)
            If disposing Then chartTip.Dispose()
            MyBase.Dispose(disposing)
        End Sub

        Private Sub Build()
            Dim root As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4, .BackColor = Theme.ContentBg}
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 50))    ' title
            root.RowStyles.Add(New RowStyle(SizeType.Absolute, 118))   ' KPI row
            root.RowStyles.Add(New RowStyle(SizeType.Percent, 47.0F))  ' Figure 1 + Figure 2
            root.RowStyles.Add(New RowStyle(SizeType.Percent, 53.0F))  ' Table 1 + Figure 3
            Me.Controls.Add(root)

            Dim titleRow As New Panel With {.Dock = DockStyle.Fill, .BackColor = Theme.ContentBg, .Margin = New Padding(0)}
            titleRow.Controls.Add(New Label With {.Text = "Dashboard", .Font = Theme.AppFont(20.0F, FontStyle.Bold),
                                                  .ForeColor = Theme.TextDark, .AutoSize = True, .Location = New Point(0, 4)})
            Dim asOf As New Label With {.Text = "As of " & DateTime.Now.ToString("dddd, MMMM d, yyyy  h:mm tt"),
                                        .Font = Theme.AppFont(10.0F), .ForeColor = Theme.TextMuted, .AutoSize = True,
                                        .Anchor = AnchorStyles.Top Or AnchorStyles.Right}
            titleRow.Controls.Add(asOf)
            AddHandler titleRow.Resize, Sub() asOf.Location = New Point(titleRow.Width - asOf.Width - 4, 16)
            root.Controls.Add(titleRow, 0, 0)

            ' --- KPI cards (all values from InventoryService) ---
            Dim kpis As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 5, .RowCount = 1, .BackColor = Theme.ContentBg}
            For i = 0 To 4
                kpis.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 20.0F))
            Next
            root.Controls.Add(kpis, 0, 1)

            Dim critical = stock.Where(Function(s) s.Status = StockStatus.Critical).Count()
            Dim low = stock.Where(Function(s) s.Status = StockStatus.Low).Count()
            Dim outCount = stock.Where(Function(s) s.Status = StockStatus.OutOfStock).Count()
            Dim reorder = critical + low
            Dim units = stock.Sum(Function(s) Math.Max(0, s.OnHand))
            Dim value = stock.Sum(Function(s) s.StockValue)

            kpis.Controls.Add(KpiCard("UNITS IN STOCK", units.ToString("N0"), String.Format("across {0} item(s)", stock.Count), False), 0, 0)
            kpis.Controls.Add(KpiCard("INVENTORY VALUE", UiHelpers.Money(value), "on-hand qty x unit cost", False), 1, 0)
            kpis.Controls.Add(KpiCard("NEEDS REORDER", reorder.ToString(), ReorderCaption(critical, low), reorder > 0), 2, 0)
            kpis.Controls.Add(KpiCard("OUT OF STOCK", outCount.ToString(), If(outCount > 0, "item(s) with zero stock", "every item has stock"), outCount > 0), 3, 0)
            kpis.Controls.Add(KpiCard("TRANSACTIONS", TransactionRepository.CountThisMonth().ToString(),
                                      String.Format("this month  ({0} today)", TransactionRepository.CountToday()), False), 4, 0)

            ' --- Middle band: Figure 1 (left) + Figure 2 (right) ---
            Dim mid As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1, .BackColor = Theme.ContentBg}
            mid.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 58.0F))
            mid.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 42.0F))
            mid.Padding = New Padding(0, 14, 0, 0)
            root.Controls.Add(mid, 0, 2)
            mid.Controls.Add(BuildMovementFigure(), 0, 0)
            mid.Controls.Add(BuildStatusFigure(), 1, 0)

            ' --- Bottom band: Table 1 (left) + Figure 3 (right) ---
            Dim bottom As New TableLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1, .BackColor = Theme.ContentBg}
            bottom.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 58.0F))
            bottom.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 42.0F))
            bottom.Padding = New Padding(0, 14, 0, 0)
            root.Controls.Add(bottom, 0, 3)
            bottom.Controls.Add(BuildActivityTable(), 0, 0)
            bottom.Controls.Add(BuildFigure3(), 1, 0)
        End Sub

        ''' <summary>Explains a zero differently from a real count - "0" alone reads as broken.</summary>
        Private Function ReorderCaption(critical As Integer, low As Integer) As String
            If critical + low > 0 Then Return String.Format("{0} critical, {1} low", critical, low)
            If Not stock.Any(Function(s) s.Item.ReorderThreshold > 0) Then Return "no reorder levels set yet"
            Return "all stocked items above reorder level"
        End Function

        Private Function KpiCard(title As String, value As String, caption As String, alert As Boolean) As Control
            Dim fill = If(alert, Theme.SidebarBg, Theme.CardBg)
            Dim card As New RoundedPanel With {.Dock = DockStyle.Fill, .Margin = New Padding(0, 0, 14, 0), .FillColor = fill,
                                               .BackColor = Theme.ContentBg, .AccentStrip = Not alert}
            Dim valueColor = If(alert, Theme.Accent, Theme.TextDark)
            ' Muted grey is unreadable on the navy alert card - use the on-navy tint there.
            Dim labelColor = If(alert, Theme.TextOnNavy, Theme.TextMuted)
            card.Controls.Add(New Label With {.Text = title, .Font = Theme.AppFont(9.0F, FontStyle.Bold), .ForeColor = labelColor,
                                              .AutoSize = True, .Location = New Point(16, 16), .BackColor = fill})
            ' Money values need a smaller face so long figures do not clip.
            Dim longValue = value.Length > 8
            card.Controls.Add(New Label With {.Text = value, .Font = Theme.AppFont(If(longValue, 18.0F, 24.0F), FontStyle.Bold),
                                              .ForeColor = valueColor, .AutoSize = True,
                                              .Location = New Point(14, If(longValue, 44, 38)), .BackColor = fill})
            card.Controls.Add(New Label With {.Text = caption, .Font = Theme.AppFont(9.0F), .ForeColor = labelColor,
                                              .AutoSize = True, .Location = New Point(16, 84), .BackColor = fill})
            Return card
        End Function

        ''' <summary>Card with a numbered caption and a description line; returns the drawing surface.</summary>
        Private Function FigureCard(caption As String, description As String, rightMargin As Integer,
                                    ByRef body As Panel, ByRef captionLabel As Label, ByRef descLabel As Label) As RoundedPanel
            Dim card As New RoundedPanel With {.Dock = DockStyle.Fill, .Margin = New Padding(0, 0, rightMargin, 0),
                                               .FillColor = Theme.CardBg, .BackColor = Theme.ContentBg}
            captionLabel = New Label With {.Text = caption, .Font = Theme.AppFont(11.5F, FontStyle.Bold), .ForeColor = Theme.TextDark,
                                           .AutoSize = True, .Location = New Point(16, 12), .BackColor = Theme.CardBg}
            descLabel = New Label With {.Text = description, .Font = Theme.AppFont(9.25F), .ForeColor = Theme.TextMuted,
                                        .AutoSize = True, .Location = New Point(17, 36), .BackColor = Theme.CardBg}
            card.Controls.Add(captionLabel)
            card.Controls.Add(descLabel)

            Dim surface As New Panel With {.Location = New Point(14, 62), .BackColor = Theme.CardBg, .Size = New Size(300, 160)}
            GetType(Panel).GetProperty("DoubleBuffered", Reflection.BindingFlags.Instance Or Reflection.BindingFlags.NonPublic).SetValue(surface, True, Nothing)
            AddHandler card.Resize, Sub(s, e)
                                        surface.Size = New Size(Math.Max(10, card.Width - 34), Math.Max(10, card.Height - 76))
                                        surface.Invalidate()
                                    End Sub
            card.Controls.Add(surface)
            body = surface
            Return card
        End Function

        ' ================= Figure 1: daily stock movement =================
        Private Function BuildMovementFigure() As Control
            ' Widen the window until it actually contains movement, so the card is never a blank box.
            movement = TransactionRepository.DailyMovementByType(7)
            chartDays = 7
            If Not HasMovement() Then
                For Each span In New Integer() {30, 90, 365}
                    movement = TransactionRepository.DailyMovementByType(span)
                    chartDays = span
                    If HasMovement() Then Exit For
                Next
            End If
            If Not HasMovement() Then chartDays = 7 : movement = TransactionRepository.DailyMovementByType(7)

            Dim cap As Label = Nothing, desc As Label = Nothing
            Dim card = FigureCard("Daily Stock Movement", MovementDescription(), 14, chartPanel, cap, desc)
            AddHandler chartPanel.Paint, AddressOf PaintMovement
            AddHandler chartPanel.MouseMove, AddressOf MovementHover
            AddHandler chartPanel.MouseLeave, Sub()
                                                  hoverIndex = -1
                                                  chartTip.Hide(chartPanel)
                                                  chartPanel.Invalidate()
                                              End Sub
            Return card
        End Function

        Private Function HasMovement() As Boolean
            Return movement IsNot Nothing AndAlso movement.Any(Function(m) m.InQty > 0 OrElse m.OutQty > 0)
        End Function

        Private Function PeriodText() As String
            Select Case chartDays
                Case 7 : Return "last 7 days"
                Case 30 : Return "last 30 days"
                Case 90 : Return "last 90 days"
                Case Else : Return "last 12 months"
            End Select
        End Function

        Private Function MovementDescription() As String
            If Not HasMovement() Then Return "Units stocked in vs. stocked out per day - no activity recorded yet"
            Dim tin = movement.Sum(Function(m) m.InQty)
            Dim tout = movement.Sum(Function(m) m.OutQty)
            Return String.Format("Units stocked in vs. stocked out per day, {0}  (in: {1:N0}, out: {2:N0})", PeriodText(), tin, tout)
        End Function

        ' Plot-area geometry shared by painting and hit-testing.
        Private Const PadL As Integer = 58, PadB As Integer = 44, PadT As Integer = 30, PadR As Integer = 10

        Private Sub PaintMovement(sender As Object, e As PaintEventArgs)
            Dim g = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim p = DirectCast(sender, Panel)

            If Not HasMovement() Then
                DrawEmptyState(g, p, "No stock movement recorded yet.", "Record a stock in or out to see activity here.")
                Return
            End If

            Dim areaW = p.Width - PadL - PadR
            Dim areaH = p.Height - PadB - PadT
            If areaW <= 20 OrElse areaH <= 20 Then Return

            Dim maxV = Math.Max(1, movement.Max(Function(m) Math.Max(m.InQty, m.OutQty)))
            ' At most one gridline per ~20px so labels never overlap in a short card.
            Dim maxTicks = Math.Max(1, Math.Min(4, areaH \ 20))
            Dim stepV = NiceStep(maxV / CDbl(maxTicks))
            Dim axisMax = stepV * CInt(Math.Ceiling(maxV / CDbl(stepV)))
            Dim ticks = axisMax \ stepV

            ' Legend (top-right)
            DrawLegend(g, p.Width - 190, 2, {Tuple.Create("Stock In", Theme.OkGreen), Tuple.Create("Stock Out", Theme.DangerRed)})

            ' Gridlines + y-axis labels
            Using gp As New Pen(Theme.ChartGrid)
                Using f = Theme.AppFont(8.5F)
                    For i = 0 To ticks
                        Dim yy = PadT + areaH - CInt(areaH * i / CDbl(ticks))
                        g.DrawLine(gp, PadL, yy, PadL + areaW, yy)
                        TextRenderer.DrawText(g, (stepV * i).ToString("N0"), f, New Rectangle(0, yy - 9, PadL - 8, 18),
                                              Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.VerticalCenter)
                    Next
                End Using
            End Using
            Using axis As New Pen(Theme.BorderStrong, 1.5F)
                g.DrawLine(axis, PadL, PadT + areaH, PadL + areaW, PadT + areaH)
            End Using

            ' Axis titles
            Using f = Theme.AppFont(8.75F, FontStyle.Bold)
                TextRenderer.DrawText(g, "Date", f, New Rectangle(PadL, p.Height - 18, areaW, 18), Theme.TextMuted,
                                      TextFormatFlags.HorizontalCenter)
                Dim st = g.Save()
                g.TranslateTransform(2, PadT + areaH / 2.0F)
                g.RotateTransform(-90)
                Using b As New SolidBrush(Theme.TextMuted)
                    Using sf As New StringFormat With {.Alignment = StringAlignment.Center}
                        g.DrawString("Quantity (units)", f, b, 0, 0, sf)
                    End Using
                End Using
                g.Restore(st)
            End Using

            Dim n = movement.Count
            Dim slot = areaW / CSng(n)
            Dim yOf = Function(v As Integer) PadT + areaH - CSng(v / CDbl(axisMax)) * areaH

            If hoverIndex >= 0 AndAlso hoverIndex < n Then
                Using b As New SolidBrush(Color.FromArgb(60, Theme.CardBgAlt))
                    g.FillRectangle(b, PadL + slot * hoverIndex, PadT, slot, areaH)
                End Using
            End If

            If n <= 14 Then
                ' Grouped bars: In (green) beside Out (red), value printed on top.
                Dim barW = Math.Max(5.0F, Math.Min(26.0F, slot * 0.32F))
                For i = 0 To n - 1
                    Dim cx = PadL + slot * i + slot / 2.0F
                    DrawBar(g, cx - barW - 1, barW, movement(i).InQty, yOf, areaH, Theme.OkGreen)
                    DrawBar(g, cx + 1, barW, movement(i).OutQty, yOf, areaH, Theme.DangerRed)
                Next
            Else
                ' Many days read better as two lines.
                For Each series In {Tuple.Create(True, Theme.OkGreen), Tuple.Create(False, Theme.DangerRed)}
                    Dim pts(n - 1) As PointF
                    For i = 0 To n - 1
                        Dim v = If(series.Item1, movement(i).InQty, movement(i).OutQty)
                        pts(i) = New PointF(PadL + slot * i + slot / 2.0F, yOf(v))
                    Next
                    Using pen As New Pen(series.Item2, 2.0F) With {.LineJoin = LineJoin.Round}
                        g.DrawLines(pen, pts)
                    End Using
                Next
            End If

            ' X-axis labels - thinned so they never overlap
            Dim stepX = Math.Max(1, CInt(Math.Ceiling(n / 8.0)))
            Using f = Theme.AppFont(8.5F)
                For i = 0 To n - 1 Step stepX
                    Dim lbl = If(chartDays <= 7, movement(i).Day.ToString("ddd M/d"), movement(i).Day.ToString("MMM d"))
                    Dim lw = 70
                    Dim cxp = CInt(PadL + slot * i + slot / 2.0F)
                    Dim lx = Math.Max(0, Math.Min(p.Width - lw, cxp - lw \ 2))
                    TextRenderer.DrawText(g, lbl, f, New Rectangle(lx, PadT + areaH + 5, lw, 18),
                                          Theme.TextDark, TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPrefix)
                Next
            End Using
        End Sub

        Private Sub DrawBar(g As Graphics, x As Single, w As Single, v As Integer,
                            yOf As Func(Of Integer, Single), areaH As Integer, c As Color)
            If v <= 0 Then Return
            Dim top = yOf(v)
            Dim h = Math.Max(2.0F, PadT + areaH - top)
            Using b As New SolidBrush(c)
                Using path = Theme.RoundedRect(New Rectangle(CInt(x), CInt(PadT + areaH - h), CInt(w), CInt(h)), 3)
                    g.FillPath(b, path)
                End Using
            End Using
            Using f = Theme.AppFont(8.0F, FontStyle.Bold)
                TextRenderer.DrawText(g, v.ToString("N0"), f, New Rectangle(CInt(x - 12), CInt(PadT + areaH - h - 16), CInt(w + 24), 15),
                                      Theme.TextDark, TextFormatFlags.HorizontalCenter Or TextFormatFlags.NoPadding)
            End Using
        End Sub

        Private Sub MovementHover(sender As Object, e As MouseEventArgs)
            If Not HasMovement() Then Return
            Dim areaW = chartPanel.Width - PadL - PadR
            Dim idx = -1
            If e.X >= PadL AndAlso e.X < PadL + areaW AndAlso areaW > 0 Then
                idx = Math.Min(movement.Count - 1, CInt(Math.Floor((e.X - PadL) / (areaW / CDbl(movement.Count)))))
            End If
            If idx = hoverIndex Then Return
            hoverIndex = idx
            chartPanel.Invalidate()
            If idx < 0 Then chartTip.Hide(chartPanel) : Return
            Dim m = movement(idx)
            chartTip.Show(String.Format("{0:ddd, MMM d, yyyy}{1}Stock in: {2:N0}{1}Stock out: {3:N0}", m.Day, vbCrLf, m.InQty, m.OutQty),
                          chartPanel, e.X + 14, e.Y + 10)
        End Sub

        ''' <summary>A round step (1, 2, 5 x 10^n) so axis labels are whole numbers without repeats.</summary>
        Friend Shared Function NiceStep(raw As Double) As Integer
            If raw <= 1 Then Return 1
            Dim mag = Math.Pow(10, Math.Floor(Math.Log10(raw)))
            Dim r = raw / mag
            Dim n = If(r <= 1, 1, If(r <= 2, 2, If(r <= 5, 5, 10)))
            Return CInt(n * mag)
        End Function

        Private Sub DrawLegend(g As Graphics, x As Integer, y As Integer, entries As IEnumerable(Of Tuple(Of String, Color)))
            Using f = Theme.AppFont(9.0F)
                For Each en In entries
                    Using b As New SolidBrush(en.Item2)
                        Using path = Theme.RoundedRect(New Rectangle(x, y + 4, 12, 12), 3)
                            g.FillPath(b, path)
                        End Using
                    End Using
                    Dim w = TextRenderer.MeasureText(en.Item1, f).Width
                    TextRenderer.DrawText(g, en.Item1, f, New Point(x + 16, y + 1), Theme.TextDark)
                    x += 16 + w + 14
                Next
            End Using
        End Sub

        ' ================= Figure 2: stock status overview =================
        Private Function BuildStatusFigure() As Control
            statusCounts = StatusOrder.Select(Function(st) New KeyValuePair(Of StockStatus, Integer)(st, stock.Where(Function(s) s.Status = st).Count())).ToList()
            Dim body As Panel = Nothing, cap As Label = Nothing, desc As Label = Nothing
            Dim card = FigureCard("Stock Status Overview",
                                  String.Format("Number of items at each stock level ({0} items)", stock.Count), 0, body, cap, desc)
            AddHandler body.Paint, AddressOf PaintStatus
            Return card
        End Function

        Private Sub PaintStatus(sender As Object, e As PaintEventArgs)
            Dim g = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim p = DirectCast(sender, Panel)
            Dim total = statusCounts.Sum(Function(kv) kv.Value)
            If total = 0 Then
                DrawEmptyState(g, p, "No supplies yet.", "Add items on the Supplies screen.")
                Return
            End If

            ' Donut on the left
            ' Capped at 190px: on a large screen an uncapped ring pushed the legend out of the card.
            Dim d = Math.Max(40, Math.Min(Math.Min(p.Height - 8, CInt(p.Width * 0.42)), 190))
            Dim ring = New Rectangle(4, (p.Height - d) \ 2, d, d)
            Dim thick = Math.Max(14, Math.Min(30, d \ 5))
            Dim r = Rectangle.Inflate(ring, -thick \ 2, -thick \ 2)
            Dim start = -90.0F
            For Each kv In statusCounts
                If kv.Value = 0 Then Continue For
                Dim sweep = 360.0F * kv.Value / total
                Using pen As New Pen(Theme.StatusSwatch(kv.Key), thick)
                    ' A single level fills the ring: draw a full circle, not a 359.9° arc with a gap.
                    If sweep >= 359.99F Then g.DrawEllipse(pen, r) Else g.DrawArc(pen, r, start, sweep)
                End Using
                start += sweep
            Next

            ' Centre label: number over "items", sized to the hole and stacked by measured height.
            Dim hole = d - thick * 2
            Using fNum = Theme.AppFont(Math.Max(11.0F, Math.Min(22.0F, hole / 4.5F)), FontStyle.Bold), fSub = Theme.AppFont(9.0F)
                Dim hNum = TextRenderer.MeasureText(total.ToString("N0"), fNum).Height
                Dim hSub = TextRenderer.MeasureText("items", fSub).Height
                Dim top = ring.Y + (d - hNum - hSub + 4) \ 2
                TextRenderer.DrawText(g, total.ToString("N0"), fNum, New Rectangle(ring.X, top, d, hNum), Theme.TextDark,
                                      TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
                TextRenderer.DrawText(g, "items", fSub, New Rectangle(ring.X, top + hNum - 4, d, hSub), Theme.TextMuted,
                                      TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
            End Using

            ' Legend on the right: swatch, label, count, share
            Dim lx = ring.Right + 22
            Dim lw = Math.Min(p.Width - lx, 320)
            If lw < 120 Then Return
            Dim rowH = Math.Min(30, Math.Max(15, p.Height \ statusCounts.Count))
            Dim y = Math.Max(0, (p.Height - rowH * statusCounts.Count) \ 2)
            Dim fs = If(rowH < 20, 8.5F, 9.5F)
            Using f = Theme.AppFont(fs), fb = Theme.AppFont(fs, FontStyle.Bold)
                For Each kv In statusCounts
                    Dim faded = kv.Value = 0
                    Dim sw = Theme.StatusSwatch(kv.Key)
                    Using b As New SolidBrush(If(faded, Color.FromArgb(90, sw), sw))
                        Using path = Theme.RoundedRect(New Rectangle(lx, y + (rowH - 12) \ 2, 12, 12), 3)
                            g.FillPath(b, path)
                        End Using
                    End Using
                    Dim fore = If(faded, Theme.TextMuted, Theme.TextDark)
                    TextRenderer.DrawText(g, StockLevels.Label(kv.Key), f, New Rectangle(lx + 18, y, lw - 110, rowH), fore,
                                          TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis)
                    TextRenderer.DrawText(g, kv.Value.ToString(), fb, New Rectangle(lx + lw - 92, y, 36, rowH), fore,
                                          TextFormatFlags.Right Or TextFormatFlags.VerticalCenter)
                    TextRenderer.DrawText(g, (kv.Value / CDbl(total)).ToString("P0"), f, New Rectangle(lx + lw - 52, y, 50, rowH),
                                          Theme.TextMuted, TextFormatFlags.Right Or TextFormatFlags.VerticalCenter)
                    y += rowH
                Next
            End Using
        End Sub

        ' ================= Table 1: recent transactions =================
        Private Function BuildActivityTable() As Control
            Dim card As New RoundedPanel With {.Dock = DockStyle.Fill, .Margin = New Padding(0, 0, 14, 0), .FillColor = Theme.CardBg,
                                               .BackColor = Theme.ContentBg, .Padding = New Padding(14, 64, 16, 16)}
            card.Controls.Add(New Label With {.Text = "Recent Transactions", .Font = Theme.AppFont(11.5F, FontStyle.Bold),
                                              .ForeColor = Theme.TextDark, .AutoSize = True, .Location = New Point(16, 12), .BackColor = Theme.CardBg})
            card.Controls.Add(New Label With {.Text = "The 10 most recent stock in and stock out entries, newest first (hover for details)",
                                              .Font = Theme.AppFont(9.25F), .ForeColor = Theme.TextMuted, .AutoSize = True,
                                              .Location = New Point(17, 36), .BackColor = Theme.CardBg})
            grid = New DataGridView With {.Dock = DockStyle.Fill}
            UiHelpers.StyleGrid(grid)
            grid.ColumnHeadersHeight = 40
            grid.RowTemplate.Height = 38
            grid.ColumnHeadersDefaultCellStyle.Font = Theme.AppFont(10.0F, FontStyle.Bold)
            grid.Columns.Add("Date", "Date & Time")
            grid.Columns.Add("Item", "Item")
            grid.Columns.Add("Type", "Type")
            grid.Columns.Add("Qty", "Qty")
            grid.Columns("Date").DefaultCellStyle.Format = "MMM d, h:mm tt"
            grid.Columns("Date").ToolTipText = "Full date and time on hover"
            grid.DefaultCellStyle.Font = Theme.AppFont(10.0F)
            UiHelpers.SetMinColumnWidths(grid, 124, 110, 104, 48)
            UiHelpers.SetFillWeights(grid, 24, 46, 19, 11)
            UiHelpers.AlignRight(grid, "Qty")
            UiHelpers.UsePillColumn(grid, "Type")
            card.Controls.Add(grid)

            For Each t In TransactionRepository.Query(topN:=10)
                Dim idx = grid.Rows.Add(t.TransactionDate, t.ItemName, If(t.Type = "Out", "Stock Out", "Stock In"), t.Quantity)
                UiHelpers.SetPill(grid.Rows(idx), "Type", Theme.TypePill(t.Type))
                grid.Rows(idx).Cells("Date").ToolTipText = t.TransactionDate.ToString("dddd, MMMM d, yyyy  h:mm tt")
                Dim detail = If(t.Type = "In", t.Source, t.Reason)
                grid.Rows(idx).Cells("Item").ToolTipText = t.ItemName & If(String.IsNullOrWhiteSpace(detail), "", " - " & detail)
            Next
            UiHelpers.ShowEmptyMessage(grid, "No transactions yet - record a stock in on the Stock In/Out screen.")
            Return card
        End Function

        ' ================= Figure 3: category / value =================
        Private Function BuildFigure3() As Control
            categories = stock.
                GroupBy(Function(s) If(String.IsNullOrWhiteSpace(s.Item.Category), "Uncategorised", s.Item.Category)).
                Select(Function(gr) New KeyValuePair(Of String, Integer)(gr.Key, gr.Sum(Function(s) Math.Max(0, s.OnHand)))).
                OrderByDescending(Function(kv) kv.Value).ThenBy(Function(kv) kv.Key).ToList()
            topValue = stock.Where(Function(s) s.StockValue > 0).OrderByDescending(Function(s) s.StockValue).Take(6).ToList()

            Dim card = FigureCard("", "", 0, fig3Body, lblFig3Title, lblFig3Sub)
            AddHandler fig3Body.Paint, AddressOf PaintFigure3

            ' Toggle between the two views without leaving the dashboard.
            lnkByCategory = MakeToggle("By category")
            lnkByValue = MakeToggle("By value")
            AddHandler lnkByCategory.LinkClicked, Sub() SetFig3(False)
            AddHandler lnkByValue.LinkClicked, Sub() SetFig3(True)
            card.Controls.Add(lnkByCategory)
            card.Controls.Add(lnkByValue)
            ' Toggles sit on the description line so a narrow card never overlaps the caption.
            lblFig3Sub.AutoSize = False
            lblFig3Sub.AutoEllipsis = True
            lblFig3Sub.Height = 20
            AddHandler card.Resize, Sub()
                                        lnkByValue.Location = New Point(card.Width - lnkByValue.Width - 20, 36)
                                        lnkByCategory.Location = New Point(lnkByValue.Left - lnkByCategory.Width - 10, 36)
                                        lblFig3Sub.Width = Math.Max(40, lnkByCategory.Left - lblFig3Sub.Left - 8)
                                    End Sub
            SetFig3(False)
            Return card
        End Function

        Private Function MakeToggle(text As String) As LinkLabel
            Return New LinkLabel With {.Text = text, .AutoSize = True, .Font = Theme.AppFont(9.25F), .BackColor = Theme.CardBg,
                                       .LinkBehavior = LinkBehavior.HoverUnderline, .ActiveLinkColor = Theme.AccentDeep}
        End Function

        Private Sub SetFig3(byValue As Boolean)
            fig3ByValue = byValue
            lblFig3Title.Text = If(byValue, "Top Items by Value", "Stock by Category")
            lblFig3Sub.Text = If(byValue, "On-hand quantity x unit cost, highest six items",
                                          "Total units currently in stock per category")
            For Each l In {Tuple.Create(lnkByCategory, Not byValue), Tuple.Create(lnkByValue, byValue)}
                l.Item1.LinkColor = If(l.Item2, Theme.AccentDeep, Theme.TextMuted)
                l.Item1.Font = Theme.AppFont(9.25F, If(l.Item2, FontStyle.Bold, FontStyle.Regular))
            Next
            fig3Body.Invalidate()
        End Sub

        Private Sub PaintFigure3(sender As Object, e As PaintEventArgs)
            Dim g = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim p = DirectCast(sender, Panel)

            Dim rows As List(Of Tuple(Of String, Double, String))
            If fig3ByValue Then
                If topValue.Count = 0 Then DrawEmptyState(g, p, "No stock value yet.", "Record stock in to build up value.") : Return
                rows = topValue.Select(Function(s) Tuple.Create(s.Item.Name, CDbl(s.StockValue), UiHelpers.Money(s.StockValue))).ToList()
            Else
                If categories.Count = 0 Then DrawEmptyState(g, p, "No supplies yet.", "Add items on the Supplies screen.") : Return
                rows = categories.Select(Function(kv) Tuple.Create(kv.Key, CDbl(kv.Value), kv.Value.ToString("N0") & " units")).ToList()
            End If

            Dim maxV = Math.Max(1.0, rows.Max(Function(r) r.Item2))
            Dim rowH = Math.Min(40, Math.Max(26, p.Height \ Math.Max(1, rows.Count)))
            Dim labelW = Math.Min(170, CInt(p.Width * 0.4))
            Dim valueW = If(fig3ByValue, 104, 86)
            Dim y = 0
            Using f = Theme.AppFont(9.5F), fb = Theme.AppFont(9.5F, FontStyle.Bold)
                For Each r In rows
                    If y + rowH > p.Height + 2 Then Exit For
                    TextRenderer.DrawText(g, r.Item1, f, New Rectangle(0, y, labelW - 8, rowH), Theme.TextDark,
                                          TextFormatFlags.Left Or TextFormatFlags.VerticalCenter Or TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
                    Dim trackW = p.Width - labelW - valueW - 6
                    If trackW > 10 Then
                        Dim barH = 14
                        Dim barY = y + (rowH - barH) \ 2
                        Using b As New SolidBrush(Theme.CardBgAlt)
                            Using path = Theme.RoundedRect(New Rectangle(labelW, barY, trackW, barH), 7)
                                g.FillPath(b, path)
                            End Using
                        End Using
                        Dim w = CInt(trackW * (r.Item2 / maxV))
                        If w > 0 Then
                            Using b As New SolidBrush(If(fig3ByValue, Theme.ChartBar, Theme.Accent))
                                Using path = Theme.RoundedRect(New Rectangle(labelW, barY, Math.Max(w, 8), barH), 7)
                                    g.FillPath(b, path)
                                End Using
                            End Using
                        End If
                    End If
                    TextRenderer.DrawText(g, r.Item3, fb, New Rectangle(p.Width - valueW, y, valueW, rowH), Theme.TextDark,
                                          TextFormatFlags.Right Or TextFormatFlags.VerticalCenter)
                    y += rowH
                Next
            End Using
        End Sub

        ''' <summary>Shared "nothing to show" message so empty cards explain themselves.</summary>
        Private Sub DrawEmptyState(g As Graphics, p As Panel, heading As String, hint As String)
            Using f = Theme.AppFont(10.5F, FontStyle.Bold)
                TextRenderer.DrawText(g, heading, f, New Rectangle(0, p.Height \ 2 - 20, p.Width, 22),
                                      Theme.TextMuted, TextFormatFlags.HorizontalCenter)
            End Using
            Using f = Theme.AppFont(9.25F)
                TextRenderer.DrawText(g, hint, f, New Rectangle(0, p.Height \ 2 + 4, p.Width, 20),
                                      Theme.TextMuted, TextFormatFlags.HorizontalCenter)
            End Using
        End Sub
    End Class
End Namespace
