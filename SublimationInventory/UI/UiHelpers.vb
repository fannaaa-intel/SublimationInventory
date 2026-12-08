Imports System.Drawing
Imports System.Text
Imports System.Windows.Forms

Namespace UI
    Public Module UiHelpers

        Public Sub StyleAccentButton(btn As Button)
            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderSize = 0
            btn.FlatAppearance.MouseOverBackColor = Theme.AccentHover
            btn.FlatAppearance.MouseDownBackColor = Theme.AccentDeep
            btn.BackColor = Theme.Accent
            ' Navy on gold reads at ~7:1; white on gold was only ~2.3:1.
            btn.ForeColor = Theme.SidebarBg
            btn.Font = Theme.AppFont(10.0F, FontStyle.Bold)
            btn.Cursor = Cursors.Hand
            btn.Height = 38
            ButtonSkin.Apply(btn, ButtonKind.Primary)
        End Sub

        ''' <summary>Red solid button - for destructive actions.</summary>
        Public Sub StyleDangerButton(btn As Button)
            btn.BackColor = Theme.DangerRed
            btn.ForeColor = Color.White
            btn.Font = Theme.AppFont(10.0F, FontStyle.Bold)
            btn.Height = 38
            ButtonSkin.Apply(btn, ButtonKind.Danger)
        End Sub

        ''' <summary>Navy solid button - for primary actions that sit next to a gold one.</summary>
        Public Sub StyleNavyButton(btn As Button)
            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderSize = 0
            btn.FlatAppearance.MouseOverBackColor = Theme.Shift(Theme.SidebarBg, 0.12F)
            btn.FlatAppearance.MouseDownBackColor = Theme.SidebarBgDarker
            btn.BackColor = Theme.SidebarBg
            btn.ForeColor = Color.White
            btn.Font = Theme.AppFont(10.0F, FontStyle.Bold)
            btn.Cursor = Cursors.Hand
            btn.Height = 38
            ButtonSkin.Apply(btn, ButtonKind.Navy)
        End Sub

        Public Sub StyleSecondaryButton(btn As Button)
            btn.FlatStyle = FlatStyle.Flat
            btn.FlatAppearance.BorderColor = Theme.BorderStrong
            btn.FlatAppearance.BorderSize = 1
            btn.FlatAppearance.MouseOverBackColor = Theme.SelectedRow
            btn.BackColor = Theme.CardBg
            btn.ForeColor = Theme.TextDark
            btn.Font = Theme.AppFont(10.0F, FontStyle.Bold)
            btn.Cursor = Cursors.Hand
            btn.Height = 38
            ButtonSkin.Apply(btn, ButtonKind.Secondary)
        End Sub

        ''' <summary>Peso currency symbol (U+20B1), built from a code point so file encoding can't break it.</summary>
        Public ReadOnly Peso As String = ChrW(&H20B1)

        ''' <summary>Formats a decimal as peso currency, e.g. ₱1,234.50 — use everywhere instead of "C2".</summary>
        Public Function Money(value As Decimal) As String
            Return Peso & value.ToString("N2")
        End Function

        ''' <summary>
        ''' Cell format for money columns. Store the Decimal itself in the cell and let the
        ''' grid format it - a pre-formatted string sorts as text ("₱9" after "₱10").
        ''' </summary>
        Public ReadOnly MoneyFormat As String = Peso & "#,##0.00"

        ''' <summary>
        ''' Draws the named column as rounded status badges. Each cell's Tag holds a Pill
        ''' (colours + rank); the cell Value stays plain text so it sorts, exports and
        ''' prints normally. Sorting that column orders by rank (severity), not alphabet.
        ''' </summary>
        Public Sub UsePillColumn(grid As DataGridView, columnName As String)
            Dim col = grid.Columns(columnName)
            AddHandler grid.CellPainting,
                Sub(sender, e)
                    If e.RowIndex < 0 OrElse e.ColumnIndex <> col.Index Then Return
                    Dim cell = grid.Rows(e.RowIndex).Cells(e.ColumnIndex)
                    Dim pill = TryCast(cell.Tag, Pill)
                    If pill Is Nothing Then Return
                    e.PaintBackground(e.CellBounds, (e.State And DataGridViewElementStates.Selected) <> 0)
                    Dim text = Convert.ToString(e.FormattedValue)
                    Using f = Theme.AppFont(9.25F, FontStyle.Bold)
                        Dim sz = TextRenderer.MeasureText(text, f)
                        Dim w = Math.Min(e.CellBounds.Width - 12, sz.Width + 20)
                        Dim h = 26
                        Dim x = If(col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter,
                                   e.CellBounds.X + (e.CellBounds.Width - w) \ 2, e.CellBounds.X + 10)
                        Dim r = New Rectangle(x, e.CellBounds.Y + (e.CellBounds.Height - h) \ 2, w, h)
                        e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                        Using b As New SolidBrush(pill.Back)
                            Using path = Theme.RoundedRect(r, h \ 2)
                                e.Graphics.FillPath(b, path)
                            End Using
                        End Using
                        TextRenderer.DrawText(e.Graphics, text, f, r, pill.Fore,
                                              TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or
                                              TextFormatFlags.EndEllipsis Or TextFormatFlags.NoPrefix)
                    End Using
                    e.Handled = True
                End Sub
            AddHandler grid.SortCompare,
                Sub(sender, e)
                    If e.Column.Index <> col.Index Then Return
                    Dim a = TryCast(grid.Rows(e.RowIndex1).Cells(col.Index).Tag, Pill)
                    Dim b = TryCast(grid.Rows(e.RowIndex2).Cells(col.Index).Tag, Pill)
                    e.SortResult = If(a Is Nothing, -1, a.Rank).CompareTo(If(b Is Nothing, -1, b.Rank))
                    e.Handled = True
                End Sub
        End Sub

        ''' <summary>One clickable icon inside an icon column.</summary>
        Public Class GridIcon
            ''' <summary>Segoe MDL2 Assets code point, e.g. IconEdit.</summary>
            Public Property Glyph As Char
            ''' <summary>Shown if the icon font is missing (Windows 7/8).</summary>
            Public Property Fallback As String
            Public Property Color As Color
            Public Property Tooltip As String
            ''' <summary>Called with the clicked row's index.</summary>
            Public Property OnClick As Action(Of Integer)
        End Class

        Public ReadOnly IconEdit As Char = ChrW(&HE70F)
        Public ReadOnly IconDelete As Char = ChrW(&HE74D)
        Public ReadOnly IconCancel As Char = ChrW(&HE711)

        Private Const IconFontName As String = "Segoe MDL2 Assets"
        Private ReadOnly _iconFontInstalled As Boolean = IconFontPresent()

        Private Function IconFontPresent() As Boolean
            Using fonts As New System.Drawing.Text.InstalledFontCollection()
                Return fonts.Families.Any(Function(f) f.Name = IconFontName)
            End Using
        End Function
        Private Const IconSlot As Integer = 34

        ''' <summary>
        ''' Adds an unsortable column of small icon buttons (edit, delete, remove...) to the
        ''' end of the grid, each with a hover circle, its own tooltip and a click action.
        ''' Icons replace rows of text buttons: the action sits on the row it acts on.
        ''' </summary>
        Public Function AddIconColumn(grid As DataGridView, name As String, header As String,
                                      ParamArray icons As GridIcon()) As DataGridViewColumn
            Dim col As New DataGridViewTextBoxColumn With {.Name = name, .HeaderText = header,
                .SortMode = DataGridViewColumnSortMode.NotSortable, .AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                .Width = Math.Max(TextRenderer.MeasureText(header, Theme.AppFont(11.0F, FontStyle.Bold)).Width + 24,
                                  icons.Length * IconSlot + 22),
                .Resizable = DataGridViewTriState.False}
            col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter
            grid.Columns.Add(col)

            Dim hoverRow = -1, hoverSlot = -1
            Dim tip As New ToolTip With {.InitialDelay = 250, .ReshowDelay = 80}
            AddHandler grid.Disposed, Sub() tip.Dispose()

            Dim slotRect = Function(cell As Rectangle, i As Integer) As Rectangle
                               Dim total = icons.Length * IconSlot
                               Dim x0 = cell.X + (cell.Width - total) \ 2
                               Return New Rectangle(x0 + i * IconSlot + 2, cell.Y + (cell.Height - 30) \ 2, IconSlot - 4, 30)
                           End Function
            Dim slotAt = Function(cellWidth As Integer, x As Integer) As Integer
                             Dim total = icons.Length * IconSlot
                             Dim rel = x - (cellWidth - total) \ 2
                             If rel < 0 OrElse rel >= total Then Return -1
                             Return rel \ IconSlot
                         End Function

            AddHandler grid.CellPainting,
                Sub(s, e)
                    If e.RowIndex < 0 OrElse e.ColumnIndex <> col.Index Then Return
                    Dim selected = (e.State And DataGridViewElementStates.Selected) <> 0
                    e.PaintBackground(e.CellBounds, selected)
                    e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                    For i = 0 To icons.Length - 1
                        Dim r = slotRect(e.CellBounds, i)
                        If e.RowIndex = hoverRow AndAlso i = hoverSlot Then
                            Using b As New SolidBrush(Color.FromArgb(36, icons(i).Color))
                                Using path = Theme.RoundedRect(r, 8)
                                    e.Graphics.FillPath(b, path)
                                End Using
                            End Using
                        End If
                        ' Selection is a light tint now, so icons keep their own colour.
                        Dim fore = icons(i).Color
                        If _iconFontInstalled Then
                            Using f As New Font(IconFontName, 12.0F)
                                TextRenderer.DrawText(e.Graphics, icons(i).Glyph.ToString(), f, r, fore,
                                                      TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or TextFormatFlags.NoPadding)
                            End Using
                        Else
                            Using f = Theme.AppFont(11.0F, FontStyle.Bold)
                                TextRenderer.DrawText(e.Graphics, icons(i).Fallback, f, r, fore,
                                                      TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
                            End Using
                        End If
                    Next
                    e.Handled = True
                End Sub

            AddHandler grid.CellMouseMove,
                Sub(s, e)
                    Dim row = -1, slot = -1
                    If e.RowIndex >= 0 AndAlso e.ColumnIndex = col.Index Then
                        slot = slotAt(grid.Columns(e.ColumnIndex).Width, e.X)
                        If slot >= 0 Then row = e.RowIndex
                    End If
                    If row = hoverRow AndAlso slot = hoverSlot Then Return
                    Dim oldRow = hoverRow
                    hoverRow = row : hoverSlot = If(row < 0, -1, slot)
                    If oldRow >= 0 AndAlso oldRow < grid.Rows.Count Then grid.InvalidateCell(col.Index, oldRow)
                    If row >= 0 Then
                        grid.InvalidateCell(col.Index, row)
                        Dim pt = grid.PointToClient(Cursor.Position)
                        tip.Show(icons(slot).Tooltip, grid, pt.X + 12, pt.Y + 18, 2500)
                    Else
                        tip.Hide(grid)
                    End If
                End Sub
            Dim clear As Action = Sub()
                                      If hoverRow >= 0 AndAlso hoverRow < grid.Rows.Count Then grid.InvalidateCell(col.Index, hoverRow)
                                      hoverRow = -1 : hoverSlot = -1
                                      tip.Hide(grid)
                                  End Sub
            AddHandler grid.CellMouseLeave, Sub(s, e) If e.ColumnIndex = col.Index Then clear()
            AddHandler grid.MouseLeave, Sub() clear()
            AddHandler grid.RowsRemoved, Sub()
                                             hoverRow = -1
                                             hoverSlot = -1
                                         End Sub

            AddHandler grid.CellMouseClick,
                Sub(s, e)
                    If e.Button <> MouseButtons.Left OrElse e.RowIndex < 0 OrElse e.ColumnIndex <> col.Index Then Return
                    Dim slot = slotAt(grid.Columns(e.ColumnIndex).Width, e.X)
                    If slot < 0 Then Return
                    tip.Hide(grid)
                    Dim rowIndex = e.RowIndex
                    ' Deferred: the action usually rebuilds the grid, which must not happen mid-click.
                    grid.BeginInvoke(New Action(Sub() icons(slot).OnClick.Invoke(rowIndex)))
                End Sub
            Return col
        End Function

        ''' <summary>True when the mouse event is on an icon column (so a row double-click can ignore it).</summary>
        Public Function IsIconColumn(grid As DataGridView, columnIndex As Integer, name As String) As Boolean
            Return columnIndex >= 0 AndAlso grid.Columns(columnIndex).Name = name
        End Function

        ''' <summary>Adds a row and tags one cell with a pill in one call.</summary>
        Public Sub SetPill(row As DataGridViewRow, columnName As String, pill As Pill)
            row.Cells(columnName).Tag = pill
        End Sub

        Public Sub StyleGrid(grid As DataGridView)
            ' Modern table: borderless (the card is the frame), light header, row separators
            ' instead of zebra stripes and a soft tinted selection that keeps text dark.
            grid.BorderStyle = BorderStyle.None
            grid.BackgroundColor = Theme.CardBg
            grid.EnableHeadersVisualStyles = False
            grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.GridHeaderBg
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.TextMuted
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.GridHeaderBg
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.TextMuted
            grid.ColumnHeadersDefaultCellStyle.Font = Theme.AppFont(9.75F, FontStyle.Bold)
            grid.ColumnHeadersDefaultCellStyle.Padding = New Padding(12, 0, 8, 0)
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft
            ' One-line headers: a header wrapped over two lines is harder to scan than a slightly wider column.
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False
            grid.ColumnHeadersHeight = 44
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            grid.RowHeadersVisible = False
            grid.AllowUserToAddRows = False
            grid.AllowUserToDeleteRows = False
            grid.[ReadOnly] = True
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect
            grid.MultiSelect = False
            grid.AllowUserToResizeRows = False
            grid.AllowUserToResizeColumns = False
            grid.AllowUserToOrderColumns = False
            grid.RowTemplate.Height = 44
            grid.DefaultCellStyle.Font = Theme.AppFont(10.5F)
            ' Clicked row gets a soft navy tint (signals it's picked for an action).
            grid.DefaultCellStyle.BackColor = Theme.CardBg
            grid.DefaultCellStyle.ForeColor = Theme.TextDark
            grid.DefaultCellStyle.SelectionBackColor = Theme.SelectedRow
            grid.DefaultCellStyle.SelectionForeColor = Theme.TextDark
            grid.DefaultCellStyle.Padding = New Padding(12, 0, 8, 0)
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False
            grid.GridColor = Theme.BorderColor
            grid.AlternatingRowsDefaultCellStyle.BackColor = Theme.CardBg
            grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Theme.SelectedRow
            grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Theme.TextDark
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
            grid.ScrollBars = ScrollBars.Vertical
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None
            ' Hairline under the header row (header borders are off so columns don't look boxed).
            AddHandler grid.Paint, Sub(sender, e)
                                       Dim gv = DirectCast(sender, DataGridView)
                                       If Not gv.ColumnHeadersVisible Then Return
                                       Using p As New Pen(Theme.BorderStrong)
                                           e.Graphics.DrawLine(p, 0, gv.ColumnHeadersHeight - 1, gv.Width, gv.ColumnHeadersHeight - 1)
                                       End Using
                                   End Sub


            ' --- Row hover that respects each row's own colour (e.g. low-stock amber) ---
            Dim rawBase As New Dictionary(Of Integer, Color)()   ' the row's own set BackColor (Empty if none)
            Dim effBase As New Dictionary(Of Integer, Color)()   ' the colour actually displayed at rest
            Dim hovered As Integer = -1

            Dim capture As Action(Of Integer) =
                Sub(i)
                    If i < 0 OrElse i >= grid.Rows.Count OrElse rawBase.ContainsKey(i) Then Return
                    rawBase(i) = grid.Rows(i).DefaultCellStyle.BackColor
                    effBase(i) = grid.Rows(i).Cells(0).InheritedStyle.BackColor
                End Sub

            Dim clearHover As Action =
                Sub()
                    If hovered >= 0 AndAlso hovered < grid.Rows.Count AndAlso rawBase.ContainsKey(hovered) Then
                        grid.Rows(hovered).DefaultCellStyle.BackColor = rawBase(hovered)   ' restore EXACT original
                    End If
                    hovered = -1
                End Sub

            AddHandler grid.CellMouseEnter, Sub(sender, e)
                                                Dim g = DirectCast(sender, DataGridView)
                                                If e.RowIndex < 0 Then clearHover() : Return
                                                If e.RowIndex = hovered Then Return          ' same row, don't reflash
                                                clearHover()
                                                capture(e.RowIndex)
                                                g.Rows(e.RowIndex).DefaultCellStyle.BackColor = Shade(effBase(e.RowIndex), -9, -8, -3)
                                                hovered = e.RowIndex
                                                g.Cursor = Cursors.Hand
                                            End Sub
            AddHandler grid.MouseLeave, Sub(sender, e)
                                            clearHover()
                                            grid.Cursor = Cursors.Default
                                        End Sub
            ' rows are rebuilt on Refresh/reload — drop cached colours so we re-read the fresh ones
            AddHandler grid.RowsRemoved, Sub()
                                             rawBase.Clear() : effBase.Clear() : hovered = -1
                                         End Sub
            ' No highlight until the user actually clicks a row.
            AddHandler grid.RowsAdded, Sub(sender, e) DirectCast(sender, DataGridView).ClearSelection()
        End Sub

        ''' <summary>Shifts a colour by per-channel deltas (negative = darker), clamped 0-255.</summary>
        Private Function Shade(c As Color, dr As Integer, dg As Integer, db As Integer) As Color
            If c.A = 0 Then c = Color.White   ' unset/transparent resolves to white
            Return Color.FromArgb(
                Math.Max(0, Math.Min(255, CInt(c.R) + dr)),
                Math.Max(0, Math.Min(255, CInt(c.G) + dg)),
                Math.Max(0, Math.Min(255, CInt(c.B) + db)))
        End Function

        ''' <summary>
        ''' Sets relative fill weights for columns. With AutoSizeColumnsMode.Fill the grid
        ''' shares spare width by FillWeight, so explicit weights stop one column (usually
        ''' the first) from absorbing everything and squeezing the rest into ellipses.
        ''' </summary>
        Public Sub SetFillWeights(grid As DataGridView, ParamArray weights As Integer())
            For i = 0 To Math.Min(weights.Length, grid.Columns.Count) - 1
                grid.Columns(i).FillWeight = weights(i)
            Next
        End Sub

        ''' <summary>Right-aligns the named numeric/currency columns so figures line up on their digits.</summary>
        Public Sub AlignRight(grid As DataGridView, ParamArray columnNames As String())
            For Each n In columnNames
                If grid.Columns.Contains(n) Then
                    grid.Columns(n).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
                End If
            Next
        End Sub

        ''' <summary>
        ''' Shows a centred message over an empty grid. Uses a paint overlay rather than a
        ''' placeholder row, so the "message" is never sorted, exported or printed as data.
        ''' Safe to call on every reload - the handler is attached once per grid.
        ''' </summary>
        Public Sub ShowEmptyMessage(grid As DataGridView, message As String)
            grid.Tag = message
            If _emptyHooked.Contains(grid) Then
                grid.Invalidate()
                Return
            End If
            _emptyHooked.Add(grid)
            AddHandler grid.Disposed, Sub() _emptyHooked.Remove(grid)
            AddHandler grid.Paint, Sub(sender, e)
                                       Dim gv = DirectCast(sender, DataGridView)
                                       If gv.Rows.Count > 0 Then Return
                                       Dim msg = Convert.ToString(gv.Tag)
                                       If String.IsNullOrEmpty(msg) Then Return
                                       Dim area = gv.ClientRectangle
                                       Using f = Theme.AppFont(10.0F)
                                           TextRenderer.DrawText(e.Graphics, msg, f, area, Theme.TextMuted,
                                               TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter Or
                                               TextFormatFlags.WordBreak)
                                       End Using
                                   End Sub
            grid.Invalidate()
        End Sub

        Private ReadOnly _emptyHooked As New HashSet(Of DataGridView)()

        ''' <summary>Applies sensible minimum widths so columns don't compress to unreadable widths when the grid stretches to fill.</summary>
        Public Sub SetMinColumnWidths(grid As DataGridView, ParamArray widths As Integer())
            For i = 0 To Math.Min(widths.Length, grid.Columns.Count) - 1
                grid.Columns(i).MinimumWidth = widths(i)
            Next
        End Sub

        Public Sub StyleInput(c As Control)
            c.Font = Theme.AppFont(10.5F)
            Dim tb = TryCast(c, TextBox)
            If tb IsNot Nothing Then tb.BorderStyle = BorderStyle.FixedSingle
        End Sub

        ''' <summary>Exports every visible row of a grid to a CSV file chosen by the user.</summary>
        Public Sub ExportGridToCsv(grid As DataGridView, defaultName As String)
            Using sfd As New SaveFileDialog()
                sfd.Filter = "CSV files (*.csv)|*.csv"
                sfd.FileName = defaultName
                If sfd.ShowDialog() <> DialogResult.OK Then Return
                Dim sb As New StringBuilder()
                Dim headers = grid.Columns.Cast(Of DataGridViewColumn)().
                                  Where(Function(col) col.Visible).
                                  Select(Function(col) CsvField(col.HeaderText))
                sb.AppendLine(String.Join(",", headers))
                For Each row As DataGridViewRow In grid.Rows
                    If row.IsNewRow Then Continue For
                    Dim vals As New List(Of String)()
                    For Each col As DataGridViewColumn In grid.Columns
                        ' FormattedValue, not Value: money/date cells hold raw numbers and dates.
                        If col.Visible Then vals.Add(CsvField(Convert.ToString(row.Cells(col.Index).FormattedValue)))
                    Next
                    sb.AppendLine(String.Join(",", vals))
                Next
                ' UTF-8 *with* BOM so Excel renders the peso sign instead of mojibake.
                IO.File.WriteAllText(sfd.FileName, sb.ToString(), New System.Text.UTF8Encoding(True))
                AppModal.Info(Nothing, "Exported to " & sfd.FileName, "Export complete")
            End Using
        End Sub

        Private Function CsvField(s As String) As String
            If s Is Nothing Then Return ""
            ' Spreadsheets execute a leading =, +, - or @ as a formula. Prefix with an
            ' apostrophe so exported data is always read as text, never evaluated.
            If s.Length > 0 AndAlso "=+-@".IndexOf(s(0)) >= 0 Then s = "'" & s
            If s.IndexOfAny(New Char() {","c, """"c, ChrW(10), ChrW(13)}) >= 0 Then
                Return """" & s.Replace("""", """""") & """"
            End If
            Return s
        End Function
    End Module
End Namespace