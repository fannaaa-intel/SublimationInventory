Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SublimationInventory.Models
Imports SublimationInventory.Services
Imports SublimationInventory.UI

Namespace Forms
    ''' <summary>
    ''' Confirmation step for a stock in or stock out: lists every line with its
    ''' on-hand, the quantity being added or taken and the resulting stock level, and
    ''' (for stock out) warns about items that will need reordering - so the user
    ''' checks the numbers before they are saved.
    ''' </summary>
    Public Class StockReviewDialog
        Inherits Form

        Public Class ReviewLine
            Public Property ItemName As String
            Public Property Unit As String
            Public Property OnHand As Integer
            Public Property Quantity As Integer
            Public Property After As StockStatus
        End Class

        Public ReadOnly Property Lines As List(Of ReviewLine)
        Private _drag As Boolean
        Private _dragStart, _formStart As Point

        ''' <summary>True when this reviews a stock in (quantities are added).</summary>
        Public ReadOnly Property IsStockIn As Boolean

        ''' <param name="detail">Reason (stock out) or source / supplier (stock in, may be blank).</param>
        Public Sub New(lines As List(Of ReviewLine), picked As DateTime, detail As String, notes As String, isStockIn As Boolean)
            Me.Lines = lines
            Me.IsStockIn = isStockIn
            Dim verb = If(isStockIn, "Stock In", "Stock Out")
            Dim sign = If(isStockIn, 1, -1)
            Me.StartPosition = FormStartPosition.CenterParent
            Me.FormBorderStyle = FormBorderStyle.None
            Me.ShowInTaskbar = False
            Me.BackColor = Theme.CardBg
            Me.Font = Theme.AppFont(10.0F)
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer, True)

            Const W As Integer = 720
            Dim units = lines.Sum(Function(l) l.Quantity)

            ' ---------- Header ----------
            Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 70, .BackColor = Theme.SidebarBg}
            AddHandler header.Paint, Sub(s, e)
                                         Using b As New SolidBrush(Theme.Accent)
                                             e.Graphics.FillRectangle(b, 0, header.Height - 3, header.Width, 3)
                                         End Using
                                     End Sub
            header.Controls.Add(New Label With {.Text = "Review " & verb, .ForeColor = Color.White, .Font = Theme.AppFont(15.0F, FontStyle.Bold),
                                                .AutoSize = True, .BackColor = Color.Transparent, .Location = New Point(24, 12)})
            header.Controls.Add(New Label With {.Text = If(isStockIn, "Check the quantities below. Nothing is added until you confirm.",
                                                            "Check the quantities below. Nothing is deducted until you confirm."),
                                                .ForeColor = Theme.TextOnNavy, .Font = Theme.AppFont(9.25F),
                                                .AutoSize = True, .BackColor = Color.Transparent, .Location = New Point(25, 41)})
            For Each c As Control In New Control() {header}.Concat(header.Controls.Cast(Of Control)())
                AddHandler c.MouseDown, AddressOf DragDown
                AddHandler c.MouseMove, AddressOf DragMove
                AddHandler c.MouseUp, Sub() _drag = False
            Next

            ' ---------- Details line ----------
            Dim y = 86
            Dim details = String.Format("Date: {0:MMM d, yyyy}      {1}: {2}", picked, If(isStockIn, "Source / Supplier", "Reason"),
                                        If(String.IsNullOrWhiteSpace(detail), "(not given)", detail))
            Me.Controls.Add(New Label With {.Text = details, .Font = Theme.AppFont(10.0F, FontStyle.Bold), .ForeColor = Theme.TextDark,
                                            .AutoSize = True, .Location = New Point(24, y)})
            y += 24
            If Not String.IsNullOrWhiteSpace(notes) Then
                Dim ln As New Label With {.Text = "Notes: " & notes, .Font = Theme.AppFont(9.5F), .ForeColor = Theme.TextMuted,
                                          .AutoSize = True, .MaximumSize = New Size(W - 48, 40), .Location = New Point(24, y)}
                Me.Controls.Add(ln)
                y = ln.Bottom + 6
            End If
            y += 6

            ' ---------- Lines ----------
            Dim grid As New DataGridView With {.Location = New Point(24, y), .Name = "ReviewGrid"}
            UiHelpers.StyleGrid(grid)
            grid.ColumnHeadersHeight = 38
            grid.RowTemplate.Height = 36
            grid.ColumnHeadersDefaultCellStyle.Font = Theme.AppFont(10.0F, FontStyle.Bold)
            grid.Columns.Add("Item", "Item")
            grid.Columns.Add("OnHand", "On Hand")
            grid.Columns.Add("Qty", If(isStockIn, "Add", "Take Out"))
            grid.Columns.Add("Left", If(isStockIn, "New Balance", "Remaining"))
            grid.Columns.Add("Status", "Status After")
            UiHelpers.SetFillWeights(grid, 30, 14, 14, 20, 22)
            UiHelpers.AlignRight(grid, "OnHand", "Qty", "Left")
            UiHelpers.UsePillColumn(grid, "Status")
            For Each c As DataGridViewColumn In grid.Columns
                c.SortMode = DataGridViewColumnSortMode.NotSortable
            Next
            For Each l In lines
                Dim idx = grid.Rows.Add(l.ItemName, FormatQty(l.OnHand, l.Unit), If(isStockIn, "+", "-") & FormatQty(l.Quantity, l.Unit),
                                        FormatQty(l.OnHand + sign * l.Quantity, l.Unit), StockLevels.Label(l.After))
                UiHelpers.SetPill(grid.Rows(idx), "Status", Theme.StatusPill(l.After))
                grid.Rows(idx).Cells("Qty").Style.Font = Theme.AppFont(10.5F, FontStyle.Bold)
                grid.Rows(idx).Cells("Qty").Style.ForeColor = If(isStockIn, Theme.OkGreen, Theme.DangerRed)
            Next
            Dim visibleRows = Math.Min(lines.Count, 7)
            grid.Size = New Size(W - 48, grid.ColumnHeadersHeight + visibleRows * grid.RowTemplate.Height + 3)
            Me.Controls.Add(grid)
            ' Nothing pre-selected: a navy first row reads as "already chosen".
            AddHandler Me.Shown, Sub() grid.ClearSelection()
            AddHandler grid.GotFocus, Sub() grid.ClearSelection()
            y = grid.Bottom + 12

            ' ---------- Warning ----------
            Dim warnCount = lines.Where(Function(l) StockLevels.NeedsReorder(l.After)).Count()
            If warnCount > 0 AndAlso Not isStockIn Then
                Dim box As New RoundedPanel With {.Location = New Point(24, y), .Size = New Size(W - 48, 44), .FillColor = Color.FromArgb(252, 240, 218),
                                                  .BackColor = Theme.CardBg, .BorderColor = Theme.WarnAmber, .DrawShadow = False, .CornerRadius = 8}
                box.Controls.Add(New Label With {.Text = String.Format("! {0} item(s) will be at or below the reorder level after this stock out.", warnCount),
                                                 .Font = Theme.AppFont(9.75F, FontStyle.Bold), .ForeColor = Theme.LowStockText,
                                                 .AutoSize = True, .Location = New Point(14, 12), .BackColor = Color.Transparent})
                Me.Controls.Add(box)
                y = box.Bottom + 12
            End If

            ' ---------- Footer ----------
            Me.ClientSize = New Size(W, y + 64)
            Dim footer As New Panel With {.Dock = DockStyle.Bottom, .Height = 64, .BackColor = Theme.CardBg}
            AddHandler footer.Paint, Sub(s, e)
                                         Using p As New Pen(Theme.BorderStrong, 1.5F)
                                             e.Graphics.DrawLine(p, 0, 0, footer.Width, 0)
                                         End Using
                                     End Sub
            footer.Controls.Add(New Label With {.Text = String.Format("{0} item(s), {1:N0} unit(s) in total", lines.Count, units),
                                                .Font = Theme.AppFont(10.0F, FontStyle.Bold), .ForeColor = Theme.TextDark,
                                                .AutoSize = True, .Location = New Point(24, 22)})
            Dim btnOk As New Button With {.Text = "Confirm " & verb, .Size = New Size(170, 38), .Location = New Point(W - 24 - 170, 13),
                                          .DialogResult = DialogResult.OK}
            UiHelpers.StyleAccentButton(btnOk)
            Dim btnBack As New Button With {.Text = "Back", .Size = New Size(92, 38), .Location = New Point(btnOk.Left - 10 - 92, 13),
                                            .DialogResult = DialogResult.Cancel}
            UiHelpers.StyleSecondaryButton(btnBack)
            footer.Controls.Add(btnOk)
            footer.Controls.Add(btnBack)
            Me.Controls.Add(footer)
            Me.Controls.Add(header)
            Me.AcceptButton = btnOk
            Me.CancelButton = btnBack
        End Sub

        Private Shared Function FormatQty(n As Integer, unit As String) As String
            Return n.ToString("N0") & " " & unit
        End Function

        Private Sub DragDown(s As Object, e As MouseEventArgs)
            If e.Button = MouseButtons.Left Then _drag = True : _dragStart = Cursor.Position : _formStart = Me.Location
        End Sub
        Private Sub DragMove(s As Object, e As MouseEventArgs)
            If _drag Then Me.Location = New Point(_formStart.X + (Cursor.Position.X - _dragStart.X),
                                                  _formStart.Y + (Cursor.Position.Y - _dragStart.Y))
        End Sub

        Protected Overrides Sub OnLoad(e As EventArgs)
            MyBase.OnLoad(e)
            Using path = Theme.RoundedRect(New Rectangle(0, 0, Width, Height), 14)
                Me.Region = New Region(path)
            End Using
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
            Using p As New Pen(Theme.BorderStrong, 2.0F)
                Using path = Theme.RoundedRect(New Rectangle(1, 1, Width - 3, Height - 3), 13)
                    e.Graphics.DrawPath(p, path)
                End Using
            End Using
        End Sub
    End Class
End Namespace
