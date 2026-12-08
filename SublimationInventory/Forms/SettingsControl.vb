Imports System.Drawing
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient
Imports SublimationInventory.Data
Imports SublimationInventory.Models
Imports SublimationInventory.Services
Imports SublimationInventory.UI

Namespace Forms
    ''' <summary>
    ''' System settings. Admin: Profile (business details + own account), the
    ''' thresholds that grade stock levels, and backup / restore. Cashier: own account only.
    ''' </summary>
    Public Class SettingsControl
        Inherits UserControl

        ''' <summary>Raised after the display name changes, so the sidebar can refresh.</summary>
        Public Event ProfileChanged(user As User)

        ''' <summary>Raised after a restore replaced the database - the user must sign in again.</summary>
        Public Event DatabaseRestored()

        Private _user As User
        Private ReadOnly validator As New InlineValidator()

        Private txtBizName, txtBizAddress, txtBizContact As TextBox
        Private numCritical, numHigh As NumericUpDown
        Private lblRulesExample As Label
        Private txtFullName, txtCurrentPw, txtNewPw, txtConfirmPw As TextBox
        Private lblLastBackup As Label

        Private page As Panel

        ''' <summary>Test hook: when set, the backup writes here instead of asking for a file.</summary>
        Friend Shared BackupPathOverride As String

        Public Sub New(user As User)
            _user = user
            Me.BackColor = Theme.ContentBg
            Me.Padding = New Padding(28, 22, 28, 22)
            AppSettings.Reload()
            Build()
            LoadValues()
        End Sub

        Private Sub Build()
            ' Bottom margin so the last card never sits flush against the window edge when scrolled.
            page = New Panel With {.Dock = DockStyle.Fill, .AutoScroll = True, .BackColor = Theme.ContentBg,
                                   .AutoScrollMargin = New Size(0, 28)}
            Me.Controls.Add(page)

            ' Underline tabs - one section at a time instead of a wall of boxes.
            strip = New Panel With {.Dock = DockStyle.Top, .Height = 46, .BackColor = Theme.ContentBg}
            ' The underline spans the centred column only, matching the card below it.
            AddHandler strip.Paint, Sub(s, e)
                                        Using p As New Pen(Theme.BorderStrong)
                                            e.Graphics.DrawLine(p, columnX, strip.Height - 1, columnX + columnW, strip.Height - 1)
                                        End Using
                                    End Sub
            Me.Controls.Add(strip)

            Dim title As New Panel With {.Dock = DockStyle.Top, .Height = 64, .BackColor = Theme.ContentBg}
            lblTitle = New Label With {.Text = "Settings", .Font = Theme.AppFont(20.0F, FontStyle.Bold),
                                       .ForeColor = Theme.TextDark, .AutoSize = True, .Location = New Point(0, 0)}
            lblSubtitle = New Label With {.Text = "Changes apply as soon as you save each section.",
                                          .Font = Theme.AppFont(10.0F), .ForeColor = Theme.TextMuted, .AutoSize = True, .Location = New Point(2, 38)}
            title.Controls.Add(lblTitle)
            title.Controls.Add(lblSubtitle)
            Me.Controls.Add(title)

            ' Business Profile and My Account share one "Profile" tab; a cashier only gets their account.
            Dim sections As Tuple(Of String, Control)()
            If _user.IsAdmin Then
                sections = {Tuple.Create("Profile", Stack(BuildBusinessCard(), BuildAccountCard())),
                            Tuple.Create("Stock Level Rules", CType(BuildRulesCard(), Control)),
                            Tuple.Create("Backup & Restore", CType(BuildBackupCard(), Control))}
            Else
                sections = {Tuple.Create("My Account", CType(BuildAccountCard(), Control))}
            End If
            Dim x = 0
            For i = 0 To sections.Length - 1
                Dim idx = i
                Dim w = TextRenderer.MeasureText(sections(i).Item1, Theme.AppFont(11.0F, FontStyle.Bold), Size.Empty, TextFormatFlags.NoPrefix).Width + 28
                Dim b As New Button With {.Text = sections(i).Item1, .FlatStyle = FlatStyle.Flat, .Location = New Point(x, 6),
                                          .Size = New Size(w, 36), .Font = Theme.AppFont(11.0F), .BackColor = Theme.ContentBg,
                                          .ForeColor = Theme.TextMuted, .Cursor = Cursors.Hand, .TabStop = False}
                b.UseMnemonic = False   ' show the "&" in "Backup & Restore"
                b.FlatAppearance.BorderSize = 0
                b.FlatAppearance.MouseOverBackColor = Theme.ContentBg
                b.FlatAppearance.MouseDownBackColor = Theme.ContentBg
                AddHandler b.Click, Sub() SelectTab(idx)
                strip.Controls.Add(b)
                tabBtns.Add(b)
                x += w + 6

                Dim card As Control = sections(i).Item2
                card.Visible = False
                page.Controls.Add(card)
                cards.Add(card)
            Next
            indicator = New Panel With {.Height = 3, .BackColor = Theme.Accent}
            strip.Controls.Add(indicator)
            indicator.BringToFront()

            AddHandler page.Resize, Sub() LayoutCards()
            AddHandler Me.Resize, Sub() LayoutCards()
            SelectTab(0)
        End Sub

        Private ReadOnly tabBtns As New List(Of Button)()
        Private ReadOnly cards As New List(Of Control)()
        Private indicator As Panel
        Private strip As Panel
        Private lblTitle, lblSubtitle As Label
        Private selectedTab As Integer
        ''' <summary>Left edge and width of the centred column (title, tabs and card share it).</summary>
        Private columnX As Integer, columnW As Integer = 760

        Private Sub SelectTab(idx As Integer)
            validator.ClearAll()
            For i = 0 To cards.Count - 1
                cards(i).Visible = (i = idx)
                tabBtns(i).ForeColor = If(i = idx, Theme.AccentDeep, Theme.TextMuted)
                tabBtns(i).Font = Theme.AppFont(11.0F, If(i = idx, FontStyle.Bold, FontStyle.Regular))
            Next
            selectedTab = idx
            LayoutCards()
        End Sub

        ''' <summary>
        ''' The open section sits at a comfortable reading width, centred with equal space on
        ''' both sides. The page title and the tabs line up with the card's left edge, so the
        ''' whole screen reads as one balanced column instead of hugging the left.
        ''' </summary>
        Private Sub LayoutCards()
            If page Is Nothing OrElse cards.Count = 0 Then Return
            Dim avail = page.ClientSize.Width
            columnW = Math.Max(420, Math.Min(760, avail - 6))
            columnX = Math.Max(0, (avail - columnW) \ 2)
            Dim scroll = page.AutoScrollPosition
            For Each c In cards
                c.SetBounds(columnX + scroll.X, 18 + scroll.Y, columnW, c.Height)
            Next

            ' Title and tabs follow the column.
            lblTitle.Left = columnX
            lblSubtitle.Left = columnX + 2
            Dim x = columnX
            For Each b In tabBtns
                b.Left = x
                x += b.Width + 6
            Next
            Dim sel = tabBtns(selectedTab)
            indicator.SetBounds(sel.Left, strip.Height - 3, sel.Width, 3)
            strip.Invalidate()
        End Sub

        ''' <summary>Several cards in one tab, top to bottom with a gap - each keeps its own Save button.</summary>
        Private Function Stack(ParamArray parts As Control()) As Control
            Const Gap As Integer = 18
            Dim holder As New Panel With {.BackColor = Theme.ContentBg,
                                          .Height = parts.Sum(Function(c) c.Height) + Gap * (parts.Length - 1)}
            ' Docked Top in reverse so the first part ends up on top.
            For i = parts.Length - 1 To 0 Step -1
                parts(i).Dock = DockStyle.Top
                holder.Controls.Add(parts(i))
                If i > 0 Then holder.Controls.Add(New Panel With {.Dock = DockStyle.Top, .Height = Gap, .BackColor = Theme.ContentBg})
            Next
            Return holder
        End Function

        Private Function SectionCard(title As String, subtitle As String, height As Integer) As RoundedPanel
            Dim card As New RoundedPanel With {.Height = height, .FillColor = Theme.CardBg, .BackColor = Theme.ContentBg, .AccentStrip = True}
            card.Controls.Add(New Label With {.Text = title, .Font = Theme.AppFont(13.0F, FontStyle.Bold), .ForeColor = Theme.TextDark,
                                              .AutoSize = True, .Location = New Point(22, 18), .BackColor = Theme.CardBg})
            card.Controls.Add(New Label With {.Text = subtitle, .Font = Theme.AppFont(9.5F), .ForeColor = Theme.TextMuted,
                                              .AutoSize = True, .Location = New Point(23, 46), .BackColor = Theme.CardBg})
            Return card
        End Function

        Private Function Field(card As Control, label As String, y As Integer, Optional maxLen As Integer = 100,
                               Optional password As Boolean = False) As TextBox
            card.Controls.Add(New Label With {.Text = label, .AutoSize = True, .ForeColor = Theme.TextMuted, .BackColor = Theme.CardBg,
                                              .Font = Theme.AppFont(8.5F, FontStyle.Bold), .Location = New Point(24, y)})
            Dim t As New TextBox With {.Location = New Point(24, y + 21), .Width = 360, .Font = Theme.AppFont(10.5F),
                                       .MaxLength = maxLen, .Anchor = AnchorStyles.Top Or AnchorStyles.Left}
            card.Controls.Add(t)
            ' The rounded field host is what sits in the card, so it is the one that stretches.
            Dim host = FieldBox.Wrap(t, If(password, FieldBox.GlyphLock, Nothing))
            AddHandler card.Resize, Sub() host.Width = Math.Max(200, card.Width - 52)
            If password Then PasswordToggle.Attach(t)
            Return t
        End Function

        Private Function SaveButton(card As Control, text As String, y As Integer, handler As EventHandler) As Button
            Dim b As New Button With {.Text = text, .Location = New Point(24, y), .AutoSize = False, .Width = 170}
            UiHelpers.StyleAccentButton(b)
            AddHandler b.Click, handler
            card.Controls.Add(b)
            Return b
        End Function

        ' ================= Business profile =================
        Private Function BuildBusinessCard() As Control
            Dim card = SectionCard("Business Profile", "Printed at the top of every report.", 388)
            txtBizName = Field(card, "BUSINESS NAME", 80, 100)
            txtBizAddress = Field(card, "ADDRESS", 162, 200)
            txtBizContact = Field(card, "CONTACT NUMBER / EMAIL", 244, 100)
            SaveButton(card, "Save Business Profile", 328, AddressOf OnSaveBusiness).Width = 200
            Return card
        End Function

        Private Sub OnSaveBusiness(sender As Object, e As EventArgs)
            validator.ClearAll()
            If txtBizName.Text.Trim() = "" Then
                validator.SetError(txtBizName, "The business name is required.")
                validator.FocusFirst()
                Return
            End If
            AppSettings.SetText(AppSettings.KeyBusinessName, txtBizName.Text.Trim())
            AppSettings.SetText(AppSettings.KeyBusinessAddress, txtBizAddress.Text.Trim())
            AppSettings.SetText(AppSettings.KeyBusinessContact, txtBizContact.Text.Trim())
            Toast.Notify(Me, ModalKind.Success, "Business profile saved", "Printed reports will use these details.")
        End Sub

        ' ================= Stock level rules =================
        Private Function BuildRulesCard() As Control
            Dim card = SectionCard("Stock Level Rules", "How Supplies, Reports and the Dashboard grade each item.", 356)
            card.Controls.Add(New Label With {.Text = "CRITICAL WHEN STOCK IS AT OR BELOW", .AutoSize = True, .ForeColor = Theme.TextMuted,
                                              .BackColor = Theme.CardBg, .Font = Theme.AppFont(8.5F, FontStyle.Bold), .Location = New Point(24, 80)})
            numCritical = New NumericUpDown With {.Location = New Point(24, 101), .Width = 100, .Minimum = 10, .Maximum = 90, .Increment = 5,
                                                  .Font = Theme.AppFont(10.5F)}
            card.Controls.Add(numCritical)
            FieldBox.Wrap(numCritical)
            card.Controls.Add(New Label With {.Text = "% of the item's reorder level", .AutoSize = True, .ForeColor = Theme.TextDark,
                                              .BackColor = Theme.CardBg, .Location = New Point(136, 112)})

            card.Controls.Add(New Label With {.Text = "HIGH STOCK WHEN ON HAND IS ABOVE", .AutoSize = True, .ForeColor = Theme.TextMuted,
                                              .BackColor = Theme.CardBg, .Font = Theme.AppFont(8.5F, FontStyle.Bold), .Location = New Point(24, 158)})
            numHigh = New NumericUpDown With {.Location = New Point(24, 179), .Width = 100, .Minimum = 1.5D, .Maximum = 10D, .DecimalPlaces = 1,
                                              .Increment = 0.5D, .Font = Theme.AppFont(10.5F)}
            card.Controls.Add(numHigh)
            FieldBox.Wrap(numHigh)
            card.Controls.Add(New Label With {.Text = "x the item's reorder level", .AutoSize = True, .ForeColor = Theme.TextDark,
                                              .BackColor = Theme.CardBg, .Location = New Point(136, 190)})

            lblRulesExample = New Label With {.AutoSize = True, .ForeColor = Theme.TextMuted, .BackColor = Theme.CardBg,
                                              .Font = Theme.AppFont(9.25F), .Location = New Point(24, 236)}
            card.Controls.Add(lblRulesExample)
            AddHandler numCritical.ValueChanged, Sub() UpdateRulesExample()
            AddHandler numHigh.ValueChanged, Sub() UpdateRulesExample()

            SaveButton(card, "Save Rules", 290, AddressOf OnSaveRules)
            Dim reset As New LinkLabel With {.Text = "Reset to defaults", .AutoSize = True, .Location = New Point(210, 301),
                                             .BackColor = Theme.CardBg, .LinkColor = Theme.AccentDeep, .ActiveLinkColor = Theme.AccentDeep}
            AddHandler reset.LinkClicked, Sub()
                                              numCritical.Value = AppSettings.DefaultCriticalPercent
                                              numHigh.Value = AppSettings.DefaultHighMultiplier
                                          End Sub
            card.Controls.Add(reset)
            Return card
        End Function

        ''' <summary>Worked example so the percentages mean something concrete.</summary>
        Private Sub UpdateRulesExample()
            Const R As Integer = 20
            Dim crit = StockLevels.CriticalLimit(R, CInt(numCritical.Value))
            Dim high = StockLevels.HighLimit(R, numHigh.Value)
            lblRulesExample.Text = String.Format("Example, reorder level {0}:" & vbCrLf &
                                                 "Out of Stock 0   |   Critical 1-{1}   |   Low {2}-{0}   |   Normal {3}-{4}   |   High {5}+",
                                                 R, crit, crit + 1, R + 1, high, high + 1)
        End Sub

        Private Sub OnSaveRules(sender As Object, e As EventArgs)
            AppSettings.CriticalPercent = CInt(numCritical.Value)
            AppSettings.HighMultiplier = numHigh.Value
            Toast.Notify(Me, ModalKind.Success, "Stock level rules saved",
                         String.Format("Critical at or below {0}%, High above {1:0.#}x the reorder level.", AppSettings.CriticalPercent, AppSettings.HighMultiplier))
        End Sub

        ' ================= Account =================
        Private Function BuildAccountCard() As Control
            Dim card = SectionCard("My Account", If(String.Equals(_user.Username, _user.Role, StringComparison.OrdinalIgnoreCase), "Logged in as " & _user.Username & ".", String.Format("Logged in as {0} ({1}).", _user.Username, _user.Role)), 586)
            txtFullName = Field(card, "DISPLAY NAME", 80, 100)
            SaveButton(card, "Save Name", 162, AddressOf OnSaveName)

            Dim sep As New Panel With {.Location = New Point(24, 222), .Height = 1, .Width = 360, .BackColor = Theme.BorderColor,
                                       .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right}
            AddHandler card.Resize, Sub() sep.Width = Math.Max(200, card.Width - 52)
            card.Controls.Add(sep)
            card.Controls.Add(New Label With {.Text = "Change password", .Font = Theme.AppFont(11.0F, FontStyle.Bold), .ForeColor = Theme.TextDark,
                                              .AutoSize = True, .Location = New Point(22, 236), .BackColor = Theme.CardBg})
            ' 82px per field leaves room for an error message under each 40px box.
            txtCurrentPw = Field(card, "CURRENT PASSWORD", 270, 100, True)
            txtNewPw = Field(card, "NEW PASSWORD (AT LEAST 4 CHARACTERS)", 352, 100, True)
            txtConfirmPw = Field(card, "CONFIRM NEW PASSWORD", 434, 100, True)
            SaveButton(card, "Change Password", 518, AddressOf OnChangePassword)
            Return card
        End Function

        Private Sub OnSaveName(sender As Object, e As EventArgs)
            validator.ClearAll()
            Dim name = txtFullName.Text.Trim()
            If name = "" Then
                validator.SetError(txtFullName, "Enter the name to show in the sidebar.")
                Return
            End If
            UserRepository.UpdateFullName(_user.UserId, name)
            _user.FullName = name
            RaiseEvent ProfileChanged(_user)
            Toast.Notify(Me, ModalKind.Success, "Name saved", "The sidebar now shows " & name & ".")
        End Sub

        Private Sub OnChangePassword(sender As Object, e As EventArgs)
            validator.ClearAll()
            Dim fresh = UserRepository.GetById(_user.UserId)
            If txtCurrentPw.Text = "" Then
                validator.SetError(txtCurrentPw, "Enter your current password.")
            ElseIf fresh Is Nothing OrElse Not AuthService.VerifyPassword(txtCurrentPw.Text, fresh.PasswordHash) Then
                validator.SetError(txtCurrentPw, "Current password is incorrect.")
            End If
            If txtNewPw.Text.Length < 4 Then
                validator.SetError(txtNewPw, "Use at least 4 characters.")
            ElseIf txtNewPw.Text = txtCurrentPw.Text Then
                validator.SetError(txtNewPw, "The new password must be different.")
            End If
            If txtConfirmPw.Text <> txtNewPw.Text Then validator.SetError(txtConfirmPw, "Passwords do not match.")
            If validator.HasErrors Then
                validator.FocusFirst()
                Return
            End If

            Dim hash = AuthService.HashPassword(txtNewPw.Text)
            UserRepository.UpdatePasswordHash(_user.UserId, hash)
            _user.PasswordHash = hash
            txtCurrentPw.Clear() : txtNewPw.Clear() : txtConfirmPw.Clear()
            validator.ClearAll()
            Toast.Notify(Me, ModalKind.Success, "Password changed", "Use the new password the next time you log in.")
        End Sub

        ' ================= Backup =================
        Private Function BuildBackupCard() As Control
            Dim card = SectionCard("Backup & Restore", "Save a full copy of all items, transactions, accounts and settings - or load one back.", 330)
            DirectCast(card.Controls(0), Label).UseMnemonic = False
            Dim cs As New MySqlConnectionStringBuilder(Database.ConnectionString)
            card.Controls.Add(New Label With {.Text = String.Format("Database: {0} on {1}:{2}", cs.Database, cs.Server, cs.Port),
                                              .AutoSize = True, .ForeColor = Theme.TextDark, .BackColor = Theme.CardBg, .Location = New Point(24, 80)})
            lblLastBackup = New Label With {.AutoSize = True, .ForeColor = Theme.TextMuted, .BackColor = Theme.CardBg, .Location = New Point(24, 104)}
            card.Controls.Add(lblLastBackup)
            SaveButton(card, "Back Up Now", 132, AddressOf OnBackup)

            Dim sep As New Panel With {.Location = New Point(24, 192), .Height = 1, .Width = 360, .BackColor = Theme.BorderColor}
            AddHandler card.Resize, Sub() sep.Width = Math.Max(200, card.Width - 52)
            card.Controls.Add(sep)
            card.Controls.Add(New Label With {.Text = "Restore from a backup", .Font = Theme.AppFont(11.0F, FontStyle.Bold), .ForeColor = Theme.TextDark,
                                              .AutoSize = True, .Location = New Point(22, 204), .BackColor = Theme.CardBg})
            card.Controls.Add(New Label With {.Text = "Replaces everything now in the system with the chosen backup. A safety copy of" & vbCrLf &
                                                      "the current data is saved first, and everyone signs in again afterwards.",
                                              .AutoSize = True, .ForeColor = Theme.TextMuted, .BackColor = Theme.CardBg,
                                              .Font = Theme.AppFont(9.25F), .Location = New Point(24, 230)})
            Dim btnRestore As New Button With {.Text = "Restore Backup...", .Location = New Point(24, 274), .Width = 170}
            UiHelpers.StyleSecondaryButton(btnRestore)
            btnRestore.ForeColor = Theme.DangerRed
            btnRestore.FlatAppearance.BorderColor = Theme.DangerRed
            AddHandler btnRestore.Click, AddressOf OnRestore
            card.Controls.Add(btnRestore)
            Return card
        End Function

        ''' <summary>Test hooks: restore this file / skip the confirmation.</summary>
        Friend Shared RestorePathOverride As String

        Private Sub OnRestore(sender As Object, e As EventArgs)
            Dim source = RestorePathOverride
            If source Is Nothing Then
                Using ofd As New OpenFileDialog With {.Filter = "SQL backup (*.sql)|*.sql", .Title = "Choose a backup to restore"}
                    If ofd.ShowDialog(Me.FindForm()) <> DialogResult.OK Then Return
                    source = ofd.FileName
                End Using
                Dim info As New IO.FileInfo(source)
                If Not AppModal.Confirm(Me, "Restore this backup?",
                        String.Format("The backup {0} (saved {1:MMM d, yyyy h:mm tt}) will REPLACE all current items, stock history, accounts and settings." &
                                      vbCrLf & vbCrLf & "A safety copy of the current data is saved first. You will be signed out when it finishes.",
                                      info.Name, info.LastWriteTime),
                        "Restore", danger:=True) Then Return
            End If

            ' Safety copy first, next to the app, so a wrong pick can be undone.
            Dim safetyDir = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "RJA Inventory Backups")
            Dim safety = IO.Path.Combine(safetyDir, "before_restore_" & DateTime.Now.ToString("yyyy-MM-dd_HHmmss") & ".sql")
            Dim err As String = Nothing
            Me.Cursor = Cursors.WaitCursor
            Try
                IO.Directory.CreateDirectory(safetyDir)
                err = BackupService.Run(safety)
                If err IsNot Nothing Then
                    err = "The safety copy could not be made, so nothing was restored." & vbCrLf & err
                Else
                    err = BackupService.Restore(source)
                    If err Is Nothing Then Database.Initialize()   ' upgrades an older backup (e.g. adds the Role column)
                End If
            Catch ex As Exception
                err = "The restore failed: " & ex.Message
            Finally
                Me.Cursor = Cursors.Default
            End Try
            If err IsNot Nothing Then
                AppModal.ErrorBox(Me, err, "Restore failed")
                Return
            End If
            AppModal.Success(Me, "The backup was restored. A copy of the data from before the restore was saved to:" & vbCrLf & safety &
                                 vbCrLf & vbCrLf & "Please sign in again.", "Restore complete")
            RaiseEvent DatabaseRestored()
        End Sub

        Private Sub OnBackup(sender As Object, e As EventArgs)
            Dim target = BackupPathOverride
            If target Is Nothing Then
                Using sfd As New SaveFileDialog With {.Filter = "SQL backup (*.sql)|*.sql",
                                                      .FileName = "backup_" & DateTime.Now.ToString("yyyy-MM-dd") & ".sql"}
                    If sfd.ShowDialog(Me.FindForm()) <> DialogResult.OK Then Return
                    target = sfd.FileName
                End Using
            End If

            Dim err As String = Nothing
            Me.Cursor = Cursors.WaitCursor
            Try
                err = BackupService.Run(target)
            Finally
                Me.Cursor = Cursors.Default
            End Try
            If err IsNot Nothing Then
                AppModal.ErrorBox(Me, err, "Backup failed")
                Return
            End If
            AppSettings.SetText(AppSettings.KeyLastBackup, DateTime.Now.ToString("o"))
            ShowLastBackup()
            Toast.Notify(Me, ModalKind.Success, "Backup saved", target, 6000)
        End Sub

        Private Sub ShowLastBackup()
            Dim last As DateTime
            If DateTime.TryParse(AppSettings.GetText(AppSettings.KeyLastBackup, ""), Nothing, Globalization.DateTimeStyles.RoundtripKind, last) Then
                Dim days = (DateTime.Now.Date - last.Date).Days
                lblLastBackup.Text = String.Format("Last backup: {0:MMM d, yyyy h:mm tt}{1}", last,
                                                   If(days >= 7, String.Format("  ({0} days ago - back up soon)", days), ""))
                lblLastBackup.ForeColor = If(days >= 7, Theme.LowStockText, Theme.TextMuted)
            Else
                lblLastBackup.Text = "Last backup: never - back up regularly to protect your records."
                lblLastBackup.ForeColor = Theme.LowStockText
            End If
        End Sub

        ' ================= load =================
        Private Sub LoadValues()
            txtFullName.Text = _user.FullName
            If Not _user.IsAdmin Then Return
            txtBizName.Text = AppSettings.BusinessName
            txtBizAddress.Text = AppSettings.BusinessAddress
            txtBizContact.Text = AppSettings.BusinessContact
            numCritical.Value = AppSettings.CriticalPercent
            numHigh.Value = AppSettings.HighMultiplier
            UpdateRulesExample()
            ShowLastBackup()
        End Sub
    End Class
End Namespace
