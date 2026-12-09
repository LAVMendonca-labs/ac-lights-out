using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using AcLightsOut.Core;
using AcLightsOut.Ui;

namespace AcLightsOut
{
    internal sealed class MainForm : Form
    {
        private const string TokenUrl = "https://account.smartthings.com/tokens";
        public const string RepoUrl = "https://github.com/LAVMendonca-labs/ac-lights-out";
        private const string Credit = "Powered by Claude  ·  github.com/LAVMendonca-labs/ac-lights-out";

        /// <summary>Tip jar link for the "Buy me a beer" button. The button stays hidden while this is empty.</summary>
        public const string DonateUrl = "https://ko-fi.com/lavmendoncalabs";

        private const string Keep = "keep";
        private static readonly string[] DefaultModes = { "auto", "cool", "dry", "wind" };
        private static readonly string[] DefaultSpecial = { "off", "windFree", "quiet", "smart", "speed" };
        private static readonly string[] DefaultFan = { "auto", "low", "medium", "high", "turbo" };
        private static readonly string[] DefaultDirection = { "fixed", "vertical", "horizontal", "all" };

        // Header
        private readonly Label _subtitle = new Label();
        private readonly PillButton _langPt = new PillButton(PillKind.HeaderOff, 9f) { Text = "PT", Margin = new Padding(0, 0, 6, 0) };
        private readonly PillButton _langEn = new PillButton(PillKind.HeaderOff, 9f) { Text = "EN", Margin = new Padding(0) };
        private readonly PillButton _donate = new PillButton(PillKind.Beer, 9.5f) { Margin = new Padding(0, Theme.S(10), 0, 0) };

        // Card 1
        private readonly Label _step1Title = CardTitle();
        private readonly Label _step1Sub = CardSubtitle();
        private readonly TextField _token = new TextField();
        private readonly PillButton _connect = new PillButton(PillKind.Primary) { Margin = new Padding(0) };
        private readonly LinkLabel _tokenLink = new LinkLabel();
        private readonly Label _tokenNote = Note();

        // Card 2
        private readonly Label _step2Title = CardTitle();
        private readonly Label _step2Sub = CardSubtitle();
        private readonly SelectBox _devices = new SelectBox();
        // No wrapping: a wrapping auto-size flow panel reserves a second row it never uses.
        private readonly FlowLayoutPanel _chips = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
        private readonly Card _conflict = new Card();
        private readonly Label _conflictText = new Label();
        private readonly PillButton _removeOther = new PillButton(PillKind.Danger, 9.5f) { Margin = new Padding(0) };

        // Card 3
        private readonly Label _step3Title = CardTitle();
        private readonly Label _step3Sub = CardSubtitle();
        private readonly Label _displayLabel = FieldLabel();
        private readonly Label _beepLabel = FieldLabel();
        private readonly Label _modeLabel = FieldLabel();
        private readonly Label _specialLabel = FieldLabel();
        private readonly Label _temperatureLabel = FieldLabel();
        private readonly Label _fanLabel = FieldLabel();
        private readonly Label _directionLabel = FieldLabel();
        private readonly Label _delayLabel = FieldLabel();
        private readonly SelectBox _display = new SelectBox();
        private readonly SelectBox _beep = new SelectBox();
        private readonly SelectBox _mode = new SelectBox();
        private readonly SelectBox _special = new SelectBox();
        private readonly SelectBox _temperature = new SelectBox();
        private readonly SelectBox _fan = new SelectBox();
        private readonly SelectBox _direction = new SelectBox();
        private readonly SelectBox _delay = new SelectBox();
        private readonly Label _hint = Note();
        private Card _settingsCard;
        private Card _connectCard;
        private Card _deviceCard;
        private Control _actionBar;
        private Control _fieldsGrid;

        // Actions and footer
        private readonly PillButton _save = new PillButton(PillKind.Primary);
        private readonly PillButton _applyNow = new PillButton(PillKind.Secondary);
        private readonly PillButton _remove = new PillButton(PillKind.Danger) { Margin = new Padding(0) };
        private readonly Label _statusDot = new Label { AutoSize = true, Text = "●", Margin = new Padding(0, 0, 6, 0) };
        private readonly Label _status = new Label { AutoSize = true, Margin = new Padding(0) };

        private AcService _service;
        private List<AcDevice> _acs = new List<AcDevice>();
        private AcState _state;
        private AutomationInfo _info;
        private bool _busy;
        private string _statusKey = "ready";
        private bool _statusIsError;
        private string _statusRaw;
        private bool _demo;

        public MainForm()
        {
            Text = "AC Lights Out";
            Font = Theme.Font(10f);
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Page;
            var work = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(Theme.S(720), Math.Min(Theme.S(940), work.Height - Theme.S(60)));
            MinimumSize = new Size(Theme.S(600), Theme.S(560));
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch (ArgumentException)
            {
                // Keep the default icon.
            }

            BuildLayout();
            WireEvents();
            ApplyTexts();
            UpdateEnabled();
        }

        // ---------- window chrome ----------

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                // Dark title bar, and on Windows 11 the same colour as the header.
                var dark = 1;
                DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
                var caption = Theme.HeaderTop.R | (Theme.HeaderTop.G << 8) | (Theme.HeaderTop.B << 16);
                DwmSetWindowAttribute(Handle, 35, ref caption, sizeof(int));
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        // ---------- layout ----------

        private void BuildLayout()
        {
            var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Page, Padding = new Padding(Theme.S(22), Theme.S(16), Theme.S(22), Theme.S(16)) };
            var stack = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, BackColor = Theme.Page };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            body.Controls.Add(stack);

            _connectCard = BuildConnectCard();
            _deviceCard = BuildDeviceCard();
            stack.Controls.Add(_connectCard, 0, 0);
            stack.Controls.Add(_deviceCard, 0, 1);
            _settingsCard = BuildSettingsCard();
            _settingsCard.Margin = new Padding(0);
            stack.Controls.Add(_settingsCard, 0, 2);

            // Fill first, then the docked edges: WinForms lays out docking from the last control added.
            Controls.Add(body);
            Controls.Add(BuildHeader());
            _actionBar = BuildActionBar();
            Controls.Add(_actionBar);
            AcceptButton = _connect;
        }

        private Control BuildHeader()
        {
            var header = new GradientPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(Theme.S(24), Theme.S(16), Theme.S(24), Theme.S(14)) };
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, BackColor = Color.Transparent };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var logo = new PictureBox
            {
                Size = new Size(Theme.S(60), Theme.S(60)),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                Margin = new Padding(0, Theme.S(2), Theme.S(16), 0),
                Image = LoadLogo()
            };

            var texts = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = new Padding(0) };
            var title = new Label { Text = "AC Lights Out", AutoSize = true, ForeColor = Color.White, BackColor = Color.Transparent, Font = Theme.Display(21f), Margin = new Padding(0, 0, 0, Theme.S(2)) };
            _subtitle.AutoSize = true;
            _subtitle.ForeColor = Theme.HeaderText;
            _subtitle.BackColor = Color.Transparent;
            _subtitle.Font = Theme.Font(9.75f);
            _subtitle.MaximumSize = new Size(Theme.S(400), 0);
            _subtitle.Margin = new Padding(Theme.S(1), 0, 0, Theme.S(6));
            var credit = new LinkLabel
            {
                Text = Credit,
                AutoSize = true,
                BackColor = Color.Transparent,
                Font = Theme.Font(8.5f),
                LinkColor = Theme.Link,
                ActiveLinkColor = Color.White,
                VisitedLinkColor = Theme.Link,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Margin = new Padding(Theme.S(1), 0, 0, 0)
            };
            credit.LinkClicked += (s, e) => OpenUrl(RepoUrl);
            texts.Controls.Add(title);
            texts.Controls.Add(_subtitle);
            texts.Controls.Add(credit);

            var side = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = new Padding(Theme.S(12), 0, 0, 0) };
            var langs = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = new Padding(0), Anchor = AnchorStyles.Right };
            langs.Controls.Add(_langPt);
            langs.Controls.Add(_langEn);
            side.Controls.Add(langs);
            side.Controls.Add(_donate);
            _donate.Visible = !string.IsNullOrEmpty(DonateUrl);

            grid.Controls.Add(logo, 0, 0);
            grid.Controls.Add(texts, 1, 0);
            grid.Controls.Add(side, 2, 0);
            header.Controls.Add(grid);
            return header;
        }

        private static Image LoadLogo()
        {
            var stream = typeof(MainForm).Assembly.GetManifestResourceStream("AcLightsOut.icon.png");
            return stream == null ? null : Image.FromStream(stream);
        }

        private Card BuildConnectCard()
        {
            var card = new Card();
            var grid = CardGrid(card, "1", _step1Title, _step1Sub);

            var row = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, Theme.S(12), 0, 0) };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _token.Box.UseSystemPasswordChar = true;
            _connect.Height = _token.Height;
            row.Controls.Add(_token, 0, 0);
            row.Controls.Add(_connect, 1, 0);
            grid.Controls.Add(row, 0, 2);
            grid.SetColumnSpan(row, 2);

            var links = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Margin = new Padding(0, Theme.S(10), 0, 0) };
            _tokenLink.AutoSize = true;
            _tokenLink.Font = Theme.Font(9.5f, FontStyle.Bold);
            _tokenLink.LinkColor = Theme.Accent;
            _tokenLink.ActiveLinkColor = Theme.AccentHover;
            _tokenLink.VisitedLinkColor = Theme.Accent;
            _tokenLink.LinkBehavior = LinkBehavior.HoverUnderline;
            _tokenLink.Margin = new Padding(0, 0, Theme.S(10), 0);
            _tokenNote.Margin = new Padding(0, Theme.S(1), 0, 0);
            links.Controls.Add(_tokenLink);
            links.Controls.Add(_tokenNote);
            grid.Controls.Add(links, 0, 3);
            grid.SetColumnSpan(links, 2);
            return card;
        }

        private Card BuildDeviceCard()
        {
            var card = new Card();
            var grid = CardGrid(card, "2", _step2Title, _step2Sub);
            _devices.Margin = new Padding(0, Theme.S(12), 0, 0);
            grid.Controls.Add(_devices, 0, 2);
            grid.SetColumnSpan(_devices, 2);
            grid.Controls.Add(_chips, 0, 3);
            grid.SetColumnSpan(_chips, 2);

            _conflict.FillColor = Theme.WarnBack;
            _conflict.BorderColor = Theme.WarnBorder;
            _conflict.BackColor = Theme.WarnBack;
            _conflict.Radius = Theme.S(12);
            _conflict.Padding = new Padding(Theme.S(14), Theme.S(12), Theme.S(14), Theme.S(12));
            _conflict.Margin = new Padding(0, Theme.S(14), 0, 0);
            _conflict.Visible = false;
            var warn = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, BackColor = Theme.WarnBack };
            warn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            warn.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _conflictText.AutoSize = true;
            _conflictText.ForeColor = Theme.WarnText;
            _conflictText.Font = Theme.Font(9.5f);
            _conflictText.MaximumSize = new Size(Theme.S(440), 0);
            _conflictText.Margin = new Padding(0, Theme.S(4), Theme.S(12), 0);
            warn.Controls.Add(_conflictText, 0, 0);
            warn.Controls.Add(_removeOther, 1, 0);
            _conflict.Controls.Add(warn);
            grid.Controls.Add(_conflict, 0, 4);
            grid.SetColumnSpan(_conflict, 2);
            return card;
        }

        private Card BuildSettingsCard()
        {
            var card = new Card();
            var grid = CardGrid(card, "3", _step3Title, _step3Sub);

            var fields = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = new Padding(0, Theme.S(4), 0, 0) };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            AddField(fields, 0, 0, _displayLabel, _display);
            AddField(fields, 1, 0, _beepLabel, _beep);
            AddField(fields, 0, 1, _modeLabel, _mode);
            AddField(fields, 1, 1, _specialLabel, _special);
            AddField(fields, 0, 2, _temperatureLabel, _temperature);
            AddField(fields, 1, 2, _fanLabel, _fan);
            AddField(fields, 0, 3, _directionLabel, _direction);
            AddField(fields, 1, 3, _delayLabel, _delay);
            grid.Controls.Add(fields, 0, 2);
            grid.SetColumnSpan(fields, 2);
            _fieldsGrid = fields;

            _hint.Margin = new Padding(0, Theme.S(12), 0, 0);
            grid.Controls.Add(_hint, 0, 3);
            grid.SetColumnSpan(_hint, 2);
            return card;
        }

        /// <summary>Sticky bottom bar: status on the left, actions on the right, always visible.</summary>
        private Control BuildActionBar()
        {
            // The bar grows with the status text, so long errors are never cut off.
            var bar = new Panel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, Theme.S(68)),
                BackColor = Theme.Card,
                Padding = new Padding(Theme.S(22), Theme.S(12), Theme.S(22), Theme.S(12))
            };
            bar.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, 0, bar.Width, 0);
                }
            };
            var row = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 5, RowCount = 1, BackColor = Theme.Card };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _statusDot.Font = Theme.Font(9f);
            _statusDot.Anchor = AnchorStyles.Left;
            _status.Font = Theme.Font(9.25f);
            _status.AutoSize = true;
            _status.Anchor = AnchorStyles.Left;
            _status.Margin = new Padding(0, 0, Theme.S(12), 0);
            row.Layout += (s, e) =>
            {
                // Wrap the status at the width its column actually gets.
                var widths = row.GetColumnWidths();
                var max = widths.Length > 1 ? Math.Max(Theme.S(80), widths[1] - _status.Margin.Horizontal) : 0;
                if (max > 0 && _status.MaximumSize.Width != max)
                {
                    _status.MaximumSize = new Size(max, 0);
                }
            };

            foreach (var button in new[] { _remove, _applyNow, _save })
            {
                button.Height = Theme.S(42);
                button.Anchor = AnchorStyles.Right;
            }
            _remove.Margin = new Padding(0, 0, Theme.S(10), 0);
            _applyNow.Margin = new Padding(0, 0, Theme.S(10), 0);
            _save.Margin = new Padding(0);

            row.Controls.Add(_statusDot, 0, 0);
            row.Controls.Add(_status, 1, 0);
            row.Controls.Add(_remove, 2, 0);
            row.Controls.Add(_applyNow, 3, 0);
            row.Controls.Add(_save, 4, 0);
            bar.Controls.Add(row);
            return bar;
        }

        private static TableLayoutPanel CardGrid(Card card, string number, Label title, Label subtitle)
        {
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, BackColor = Theme.Card };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            var badge = new StepBadge(number);
            grid.Controls.Add(badge, 0, 0);
            grid.SetRowSpan(badge, 2);
            grid.Controls.Add(title, 1, 0);
            grid.Controls.Add(subtitle, 1, 1);
            card.Controls.Add(grid);
            return grid;
        }

        private static void AddField(TableLayoutPanel grid, int column, int row, Label label, SelectBox box)
        {
            var cell = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                ColumnCount = 1,
                BackColor = Theme.Card,
                Margin = new Padding(column == 0 ? 0 : Theme.S(8), Theme.S(6), column == 0 ? Theme.S(8) : 0, 0)
            };
            cell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            cell.Controls.Add(label, 0, 0);
            cell.Controls.Add(box, 0, 1);
            grid.Controls.Add(cell, column, row);
        }

        private static Label CardTitle()
        {
            return new Label { AutoSize = true, Font = Theme.Display(12.5f, FontStyle.Bold), ForeColor = Theme.Text, Margin = new Padding(0, 0, 0, Theme.S(1)) };
        }

        private static Label CardSubtitle()
        {
            return new Label { AutoSize = true, Font = Theme.Font(9.5f), ForeColor = Theme.Muted, MaximumSize = new Size(Theme.S(560), 0), Margin = new Padding(0) };
        }

        private static Label FieldLabel()
        {
            return new Label { AutoSize = true, Font = Theme.Font(9f, FontStyle.Bold), ForeColor = Theme.Muted, Margin = new Padding(Theme.S(2), 0, 0, 0) };
        }

        private static Label Note()
        {
            return new Label { AutoSize = true, Font = Theme.Font(9f), ForeColor = Theme.Muted, MaximumSize = new Size(Theme.S(600), 0) };
        }

        // ---------- events ----------

        private void WireEvents()
        {
            _langPt.Click += (s, e) => SetLanguage(Strings.Portuguese);
            _langEn.Click += (s, e) => SetLanguage(Strings.English);
            _donate.Click += (s, e) => OpenUrl(DonateUrl);
            _tokenLink.LinkClicked += (s, e) => OpenUrl(TokenUrl);
            _connect.Click += async (s, e) => await ConnectAsync();
            _devices.SelectionChanged += async (s, e) => await RunAsync("loading", LoadCurrentAsync);
            _special.SelectionChanged += (s, e) => UpdateHint();
            _display.SelectionChanged += (s, e) => UpdateHint();
            _save.Click += async (s, e) => await SaveAsync();
            _applyNow.Click += async (s, e) => await ApplyNowAsync();
            _remove.Click += async (s, e) => await RemoveAsync();
            _removeOther.Click += async (s, e) => await RemoveOtherRulesAsync();
            FormClosed += (s, e) =>
            {
                if (_service != null)
                {
                    _service.Dispose();
                }
            };
        }

        private void SetLanguage(string language)
        {
            if (language != Strings.Language)
            {
                Strings.Language = language;
                ApplyTexts();
            }
        }

        private static void OpenUrl(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (System.ComponentModel.Win32Exception)
            {
                Clipboard.SetText(url);
            }
        }

        /// <summary>In demo mode nothing talks to SmartThings.</summary>
        private bool BlockedByDemo()
        {
            if (_demo)
            {
                SetStatus("demoMode", false);
            }
            return _demo;
        }

        private async Task ConnectAsync()
        {
            if (BlockedByDemo())
            {
                return;
            }
            if (string.IsNullOrWhiteSpace(_token.Box.Text))
            {
                SetStatus("needToken", true);
                _token.Box.Focus();
                return;
            }
            await RunAsync("connecting", async () =>
            {
                if (_service != null)
                {
                    _service.Dispose();
                }
                _service = new AcService(_token.Box.Text);
                _acs = await _service.GetAirConditionersAsync();
                _state = null;
                _info = null;
                _devices.SetItems(_acs.Select(a => new Choice(a.Id, a.Label, a)));
                if (_acs.Count == 0)
                {
                    UpdateChips();
                    SetStatus("noAc", true);
                    return;
                }
                await LoadCurrentAsync();
            });
        }

        private async Task LoadCurrentAsync()
        {
            var ac = SelectedAc;
            if (ac == null)
            {
                return;
            }
            _state = await _service.GetStateAsync(ac);
            _info = await _service.GetAutomationAsync(ac);
            FillSettingChoices();
            ShowSettings(_info.Settings ?? new PowerOnSettings());
            UpdateChips();
            UpdateConflicts();
            SetStatus(_info.AppRule != null ? "foundRule" : "noRule", false);
        }

        private async Task SaveAsync()
        {
            if (BlockedByDemo())
            {
                return;
            }
            var ac = SelectedAc;
            var settings = ReadSettings();
            if (settings.DoesNothing)
            {
                SetStatus("nothingSelected", true);
                return;
            }
            await RunAsync("saving", async () =>
            {
                await _service.SaveAsync(ac, settings, Strings.F("switchLabel", ac.Label));
                _info = await _service.GetAutomationAsync(ac);
                UpdateConflicts();
                UpdateHint();
                SetStatus("saved", false);
            });
        }

        private async Task ApplyNowAsync()
        {
            if (BlockedByDemo())
            {
                return;
            }
            var ac = SelectedAc;
            var settings = ReadSettings();
            await RunAsync("applying", async () =>
            {
                await _service.ApplyNowAsync(ac, settings);
                await Task.Delay(1500);
                _state = await _service.GetStateAsync(ac);
                UpdateChips();
                SetStatus("applied", false);
            });
        }

        private async Task RemoveAsync()
        {
            if (BlockedByDemo())
            {
                return;
            }
            var ac = SelectedAc;
            if (MessageBox.Show(this, Strings.T("confirmRemove"), Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            {
                return;
            }
            await RunAsync("removing", async () =>
            {
                var removed = await _service.RemoveAsync(ac, true);
                await LoadCurrentAsync();
                SetStatus(removed ? "removed" : "nothingToRemove", false);
            });
        }

        private async Task RemoveOtherRulesAsync()
        {
            var ac = SelectedAc;
            if (_info == null || _info.OtherDisplayRules.Count == 0)
            {
                return;
            }
            var names = string.Join(", ", _info.OtherRuleNames);
            if (MessageBox.Show(this, Strings.F("confirmRemoveOther", names), Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
            {
                return;
            }
            await RunAsync("removing", async () =>
            {
                foreach (var rule in _info.OtherDisplayRules)
                {
                    await _service.DeleteRuleAsync(Json.GetString(rule, "id"), ac.LocationId);
                }
                _info = await _service.GetAutomationAsync(ac);
                UpdateConflicts();
                SetStatus("removed", false);
            });
        }

        private async Task RunAsync(string busyKey, Func<Task> work)
        {
            SetBusy(true);
            SetStatus(busyKey, false);
            try
            {
                await work();
            }
            catch (ApiException ex)
            {
                if (ex.Status == 401)
                {
                    SetStatus("err401", true);
                }
                else if (ex.Status == 403)
                {
                    SetStatus("err403", true);
                }
                else if (ex.Status == 0)
                {
                    SetStatus("errNetwork", true);
                }
                else
                {
                    SetRawError(Strings.F("errGeneric", ex.Message));
                }
            }
            catch (InvalidOperationException ex)
            {
                SetRawError(ex.Message);
            }
            finally
            {
                SetBusy(false);
            }
        }

        // ---------- settings <-> controls ----------

        private AcDevice SelectedAc
        {
            get { return _devices.SelectedItem == null ? null : _devices.SelectedItem.Payload as AcDevice; }
        }

        private void FillSettingChoices()
        {
            var keep = new Choice(Keep, Strings.T("keep"));
            _display.SetItems(new[]
            {
                new Choice("off", Strings.T("displayOff")),
                new Choice("on", Strings.T("displayOn")),
                new Choice("switch", Strings.T("displaySwitch")),
                keep
            });
            _beep.SetItems(new[] { keep, new Choice("off", Strings.T("beepOff")), new Choice("on", Strings.T("beepOn")) });
            _mode.SetItems(WithKeep(keep, Supported(_state == null ? null : _state.SupportedModes, DefaultModes), "mode"));
            _special.SetItems(WithKeep(keep, Supported(_state == null ? null : _state.SupportedOptionalModes, DefaultSpecial), "special"));
            _fan.SetItems(WithKeep(keep, Supported(_state == null ? null : _state.SupportedFanModes, DefaultFan), "fan"));
            _direction.SetItems(WithKeep(keep, Supported(_state == null ? null : _state.SupportedOscillations, DefaultDirection), "direction"));

            var unit = _state == null || _state.Unit == "C" ? "°C" : "°" + _state.Unit;
            var min = _state == null ? 16 : _state.SetpointMin;
            var max = _state == null ? 30 : _state.SetpointMax;
            var temps = new List<Choice> { keep };
            for (var t = min; t <= max; t++)
            {
                temps.Add(new Choice(t.ToString(CultureInfo.InvariantCulture), t + " " + unit));
            }
            _temperature.SetItems(temps);

            var delays = new List<Choice>();
            for (var s = 0; s <= 10; s++)
            {
                delays.Add(new Choice(s.ToString(CultureInfo.InvariantCulture), Strings.F("secondsValue", s)));
            }
            _delay.SetItems(delays, _delay.SelectedValue ?? PowerOnSettings.DefaultDelaySeconds.ToString(CultureInfo.InvariantCulture));
        }

        private static IEnumerable<string> Supported(List<string> fromDevice, string[] fallback)
        {
            return fromDevice != null && fromDevice.Count > 0 ? (IEnumerable<string>)fromDevice : fallback;
        }

        private static IEnumerable<Choice> WithKeep(Choice keep, IEnumerable<string> values, string group)
        {
            yield return keep;
            foreach (var value in values)
            {
                yield return new Choice(value, Strings.Value(group, value));
            }
        }

        private static void Select(SelectBox box, string value)
        {
            if (!box.SelectValue(value))
            {
                box.SelectValue(Keep);
            }
        }

        private void ShowSettings(PowerOnSettings s)
        {
            Select(_display, s.Display == DisplayChoice.Off ? "off"
                : s.Display == DisplayChoice.On ? "on"
                : s.Display == DisplayChoice.FollowSwitch ? "switch" : Keep);
            Select(_beep, s.Beep == BeepChoice.Off ? "off" : s.Beep == BeepChoice.On ? "on" : Keep);
            Select(_mode, s.Mode ?? Keep);
            Select(_special, s.OptionalMode ?? Keep);
            Select(_temperature, s.Temperature.HasValue ? s.Temperature.Value.ToString(CultureInfo.InvariantCulture) : Keep);
            Select(_fan, s.FanMode ?? Keep);
            Select(_direction, s.Oscillation ?? Keep);
            _delay.SelectValue(Math.Max(0, Math.Min(10, s.DelaySeconds)).ToString(CultureInfo.InvariantCulture));
            UpdateHint();
        }

        private PowerOnSettings ReadSettings()
        {
            var display = _display.SelectedValue;
            var beep = _beep.SelectedValue;
            var temperature = _temperature.SelectedValue;
            int parsed;
            int delay;
            return new PowerOnSettings
            {
                Display = display == "off" ? DisplayChoice.Off
                    : display == "on" ? DisplayChoice.On
                    : display == "switch" ? DisplayChoice.FollowSwitch
                    : DisplayChoice.NoChange,
                Beep = beep == "off" ? BeepChoice.Off : beep == "on" ? BeepChoice.On : BeepChoice.NoChange,
                Mode = ValueOrNull(_mode),
                OptionalMode = ValueOrNull(_special),
                Temperature = temperature != null && temperature != Keep && int.TryParse(temperature, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)
                    ? (int?)parsed
                    : null,
                FanMode = ValueOrNull(_fan),
                Oscillation = ValueOrNull(_direction),
                DelaySeconds = int.TryParse(_delay.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out delay) ? delay : PowerOnSettings.DefaultDelaySeconds,
                SwitchDeviceId = _info != null && _info.Settings != null ? _info.Settings.SwitchDeviceId : null
            };
        }

        private static string ValueOrNull(SelectBox box)
        {
            var value = box.SelectedValue;
            return value == null || value == Keep || !box.Enabled ? null : value;
        }

        // ---------- presentation ----------

        private void ApplyTexts()
        {
            _langPt.Kind = Strings.Language == Strings.Portuguese ? PillKind.HeaderOn : PillKind.HeaderOff;
            _langEn.Kind = Strings.Language == Strings.English ? PillKind.HeaderOn : PillKind.HeaderOff;
            _langPt.Invalidate();
            _langEn.Invalidate();

            _subtitle.Text = Strings.T("subtitle");
            _donate.Text = Strings.T("donate");
            _step1Title.Text = Strings.T("step1");
            _step1Sub.Text = Strings.T("step1Sub");
            _token.Placeholder = Strings.T("tokenPlaceholder");
            _connect.Text = Strings.T("connect");
            _tokenLink.Text = Strings.T("tokenLink") + " ↗";
            _tokenNote.Text = Strings.T("tokenNote");
            _step2Title.Text = Strings.T("step2");
            _step2Sub.Text = Strings.T("step2Sub");
            _removeOther.Text = Strings.T("removeOther");
            _step3Title.Text = Strings.T("step3");
            _step3Sub.Text = Strings.T("step3Sub");
            _displayLabel.Text = Strings.T("display").ToUpper(CultureInfo.CurrentCulture);
            _beepLabel.Text = Strings.T("beep").ToUpper(CultureInfo.CurrentCulture);
            _modeLabel.Text = Strings.T("mode").ToUpper(CultureInfo.CurrentCulture);
            _specialLabel.Text = Strings.T("special").ToUpper(CultureInfo.CurrentCulture);
            _temperatureLabel.Text = Strings.T("temperature").ToUpper(CultureInfo.CurrentCulture);
            _fanLabel.Text = Strings.T("fan").ToUpper(CultureInfo.CurrentCulture);
            _directionLabel.Text = Strings.T("direction").ToUpper(CultureInfo.CurrentCulture);
            _delayLabel.Text = Strings.T("delay").ToUpper(CultureInfo.CurrentCulture);
            _save.Text = Strings.T("save");
            _applyNow.Text = Strings.T("applyNow");
            _remove.Text = Strings.T("remove");

            FillSettingChoices();
            UpdateChips();
            UpdateConflicts();
            UpdateHint();
            if (_statusRaw == null)
            {
                SetStatus(_statusKey, _statusIsError);
            }
        }

        private void UpdateChips()
        {
            _chips.SuspendLayout();
            foreach (Control old in _chips.Controls.Cast<Control>().ToList())
            {
                old.Dispose();
            }
            _chips.Controls.Clear();
            if (_state == null)
            {
                _chips.Controls.Add(new Label { AutoSize = true, Text = SelectedAc == null ? Strings.T("notConnected") : "", ForeColor = Theme.Muted, Font = Theme.Font(9.25f), Margin = new Padding(0, Theme.S(10), 0, 0) });
            }
            else
            {
                var on = _state.Switch == "on";
                _chips.Controls.Add(new Chip(Capital(on ? Strings.T("on") : Strings.T("off")), on ? Color.FromArgb(220, 252, 231) : Theme.Chip, on ? Theme.Success : Theme.Muted));
                _chips.Controls.Add(NeutralChip(Strings.Value("mode", _state.Mode)));
                var unit = _state.Unit == "C" ? "°C" : "°" + _state.Unit;
                _chips.Controls.Add(NeutralChip((_state.Setpoint.HasValue ? _state.Setpoint.Value.ToString("0.#", CultureInfo.CurrentCulture) : "?") + " " + unit));
                _chips.Controls.Add(NeutralChip(Capital(Strings.T("fanWord")) + " " + Strings.Value("fan", _state.FanMode).ToLower(CultureInfo.CurrentCulture)));
                if (_state.OptionalMode != null && _state.OptionalMode != "off")
                {
                    _chips.Controls.Add(NeutralChip(Strings.Value("special", _state.OptionalMode)));
                }
                if (_state.Lighting != null)
                {
                    _chips.Controls.Add(NeutralChip(Capital(_state.Lighting == "on" ? Strings.T("ledOn") : Strings.T("ledOff"))));
                }
                if (_state.Beep != null)
                {
                    _chips.Controls.Add(NeutralChip(Capital(_state.Beep == "on" ? Strings.T("beepIsOn") : Strings.T("beepIsOff"))));
                }
            }
            _chips.ResumeLayout();
        }

        private static Chip NeutralChip(string text)
        {
            return new Chip(text, Theme.Chip, Theme.Text);
        }

        private static string Capital(string text)
        {
            return string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0], CultureInfo.CurrentCulture) + text.Substring(1);
        }

        private void UpdateConflicts()
        {
            var show = _info != null && _info.OtherDisplayRules.Count > 0;
            _conflict.Visible = show;
            if (show)
            {
                _conflictText.Text = Strings.F("conflict", "\"" + string.Join("\", \"", _info.OtherRuleNames) + "\"");
            }
        }

        private void UpdateHint()
        {
            var special = _special.SelectedValue;
            var locked = special == "windFree" || special == "windFreeSleep";
            if (locked)
            {
                _fan.SelectValue(Keep);
                _direction.SelectValue(Keep);
            }
            // Only once an AC is loaded: a failed connect leaves _service set but no device.
            _fan.Enabled = !locked && !_busy && (_service != null || _demo) && SelectedAc != null;
            _direction.Enabled = _fan.Enabled;

            var lines = new List<string>();
            if (locked)
            {
                lines.Add(Strings.T("airflowLocked"));
            }
            if (_display.SelectedValue == "switch" && SelectedAc != null)
            {
                // The switch keeps the name it was created with, whatever the current language.
                var label = _info != null && !string.IsNullOrEmpty(_info.SwitchLabel) ? _info.SwitchLabel : Strings.F("switchLabel", SelectedAc.Label);
                var hasSwitch = _info != null && _info.Settings != null && _info.Settings.Display == DisplayChoice.FollowSwitch;
                lines.Add(hasSwitch
                    ? Strings.F("switchHint", label, _info.SwitchState == "on" ? Strings.T("displayOn").ToLower(CultureInfo.CurrentCulture) : Strings.T("displayOff").ToLower(CultureInfo.CurrentCulture))
                    : Strings.F("switchNew", label));
            }
            _hint.Text = string.Join(Environment.NewLine, lines);
            _hint.Visible = lines.Count > 0;
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            UseWaitCursor = busy;
            UpdateEnabled();
            _statusDot.ForeColor = _statusIsError ? Theme.Danger : busy ? Theme.AmberHover : Theme.Success;
        }

        private void UpdateEnabled()
        {
            var connected = (_service != null || _demo) && SelectedAc != null;
            _token.Enabled = !_busy;
            _connect.Enabled = !_busy;
            _devices.Enabled = !_busy && _acs.Count > 0;
            foreach (var box in new[] { _display, _beep, _mode, _special, _temperature, _delay })
            {
                box.Enabled = !_busy && connected;
            }
            _save.Enabled = !_busy && connected;
            _applyNow.Enabled = !_busy && connected;
            _remove.Enabled = !_busy && connected && _info != null && _info.AppRule != null;
            _removeOther.Enabled = !_busy && connected;
            UpdateHint();
        }

        private void SetStatus(string key, bool isError)
        {
            _statusKey = key;
            _statusIsError = isError;
            _statusRaw = null;
            ShowStatus(Strings.T(key), isError);
        }

        private void SetRawError(string message)
        {
            _statusRaw = message;
            _statusIsError = true;
            ShowStatus(message, true);
        }

        private void ShowStatus(string text, bool isError)
        {
            _status.Text = text;
            _status.ForeColor = isError ? Theme.Danger : Theme.Text;
            _statusDot.ForeColor = isError ? Theme.Danger : _busy ? Theme.AmberHover : Theme.Success;
        }

        // ---------- screenshots for the README ----------

        /// <summary>Where each part of the window is, in client coordinates, for the setup guide screenshots.</summary>
        public Dictionary<string, Rectangle> GuideRects()
        {
            var parts = new Dictionary<string, Control>
            {
                { "connectCard", _connectCard }, { "deviceCard", _deviceCard }, { "settingsCard", _settingsCard },
                { "actionBar", _actionBar }, { "token", _token }, { "connect", _connect }, { "devices", _devices },
                { "chips", _chips }, { "conflict", _conflict }, { "fields", _fieldsGrid }, { "save", _save },
                { "donate", _donate }
            };
            var result = new Dictionary<string, Rectangle>();
            foreach (var part in parts)
            {
                if (part.Value != null && part.Value.Visible)
                {
                    result[part.Key] = RectangleToClient(part.Value.RectangleToScreen(part.Value.ClientRectangle));
                }
            }
            return result;
        }

        /// <summary>Fills the window with sample data (no account needed) to produce screenshots.</summary>
        public void LoadDemo(bool showDonate, bool showConflict = false)
        {
            _demo = true;
            _token.Box.Text = "demo-token-demo";
            var ac = new AcDevice { Id = "demo", Label = Strings.T("demoDevice") };
            _acs = new List<AcDevice> { ac };
            _devices.SetItems(new[] { new Choice(ac.Id, ac.Label, ac) });
            _state = new AcState
            {
                Switch = "on",
                Mode = "cool",
                OptionalMode = "off",
                FanMode = "low",
                Oscillation = "all",
                Lighting = "off",
                Beep = "off",
                Setpoint = 20,
                Unit = "C"
            };
            _state.SupportedModes.AddRange(DefaultModes);
            _state.SupportedOptionalModes.AddRange(new[] { "off", "windFree", "windFreeSleep", "sleep", "quiet", "smart", "speed" });
            _state.SupportedFanModes.AddRange(DefaultFan);
            _state.SupportedOscillations.AddRange(DefaultDirection);
            _info = new AutomationInfo();
            _info.AppRule = new Dictionary<string, object>();
            if (showConflict)
            {
                _info.OtherDisplayRules.Add(new Dictionary<string, object> { { "name", Strings.T("demoOldRule") } });
            }
            FillSettingChoices();
            ShowSettings(new PowerOnSettings { Display = DisplayChoice.Off, Beep = BeepChoice.Off, Temperature = 20, FanMode = "low", Oscillation = "all" });
            UpdateChips();
            UpdateConflicts();
            _donate.Visible = showDonate || !string.IsNullOrEmpty(DonateUrl);
            if (string.IsNullOrEmpty(_donate.Text))
            {
                _donate.Text = Strings.T("donate");
            }
            UpdateEnabled();
            SetStatus("saved", false);
        }
    }
}
