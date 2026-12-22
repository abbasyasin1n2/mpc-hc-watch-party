using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: AssemblyTitle("MPC-HC Watch Party")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

public class MainForm : Form
{
    const string DefaultServer = "syncplay.pl:8999";
    static readonly string[] ServerPresets = new string[] {
        "syncplay.pl:8999", "syncplay.pl:8998", "syncplay.pl:8997", "syncplay.pl:8996", "syncplay.pl:8995"
    };

    // Header
    readonly Label titleLabel = new Label();
    readonly Label subtitleLabel = new Label();
    readonly StatusPill statusPill = new StatusPill();
    readonly ModernButton cmdBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Search, Variant = ButtonVariant.Ghost, CornerRadius = 7 };
    readonly ModernButton miniBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Mini, Variant = ButtonVariant.Ghost, CornerRadius = 7 };
    readonly ModernButton settingsBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Gear, Variant = ButtonVariant.Ghost, CornerRadius = 7 };

    // Idle Setup view
    readonly Panel idlePanel = new Panel { BackColor = Color.Transparent };
    readonly RoundedCard setupCard = new RoundedCard();
    readonly Label nameLabel = new Label();
    readonly ModernTextBox nameBox = new ModernTextBox { Text = "Guest", MaxLength = 16, Placeholder = "Your display name" };
    readonly Label codeLabel = new Label();
    readonly ModernTextBox codeBox = new ModernTextBox { Text = NewCode(), MaxLength = 35, Placeholder = "Paste or generate room code" };
    readonly ModernButton copyCodeBtn = new ModernButton { Text = "Copy", IconKind = ButtonIcon.Copy, Variant = ButtonVariant.Secondary, CornerRadius = 8 };
    readonly ModernButton newCodeBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Refresh, Variant = ButtonVariant.Secondary, CornerRadius = 8 };
    readonly ModernButton recentRoomsBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Clock, Variant = ButtonVariant.Secondary, CornerRadius = 8 };
    readonly ModernButton joinBtn = new ModernButton { Text = "Join watch party", Variant = ButtonVariant.Primary, CornerRadius = 9 };
    readonly ModernButton shareIdleBtn = new ModernButton { Text = "Copy invite text", IconKind = ButtonIcon.Share, Variant = ButtonVariant.Ghost, CornerRadius = 6 };
    readonly Label idleServerLabel = new Label();

    // Quick feature showcase card when idle
    readonly RoundedCard idleInfoCard = new RoundedCard();
    readonly Label idleInfoTitle = new Label();
    readonly Label idleInfoBody = new Label();
    readonly ModernButton idleCmdBtn = new ModernButton { Text = "Ctrl+K Commands", IconKind = ButtonIcon.Search, Variant = ButtonVariant.Secondary, CornerRadius = 7 };
    readonly ModernButton idleOpenBtn = new ModernButton { Text = "Open video", IconKind = ButtonIcon.Open, Variant = ButtonVariant.Secondary, CornerRadius = 7 };

    // Active party workspace
    readonly Panel activePanel = new Panel { BackColor = Color.Transparent, Visible = false };
    readonly RoundedCard playerCard = new RoundedCard();
    readonly Label playStateLabel = new Label();
    readonly Label videoTitleLabel = new Label();
    readonly Label timeLabel = new Label();
    readonly SeekProgressBar seekBar = new SeekProgressBar { Height = 26 };
    readonly DriftMeter driftMeter = new DriftMeter();
    readonly ModernButton back10Btn = new ModernButton { Text = "-10s", IconKind = ButtonIcon.Back10, Variant = ButtonVariant.Secondary, CornerRadius = 7 };
    readonly ModernButton playPauseBtn = new ModernButton { Text = "Play", IconKind = ButtonIcon.Play, Variant = ButtonVariant.Primary, CornerRadius = 7 };
    readonly ModernButton fwd10Btn = new ModernButton { Text = "+10s", IconKind = ButtonIcon.Forward10, Variant = ButtonVariant.Secondary, CornerRadius = 7 };
    readonly ModernButton readyBtn = new ModernButton { Text = "Ready", IconKind = ButtonIcon.Ready, Variant = ButtonVariant.Secondary, CornerRadius = 7 };
    readonly ModernButton openVideoBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Open, Variant = ButtonVariant.Secondary, CornerRadius = 7 };
    readonly ModernButton focusMpcBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Focus, Variant = ButtonVariant.Secondary, CornerRadius = 7 };

    readonly SegmentedTabs tabs = new SegmentedTabs("Party", "Chat", "Activity", "Library");
    readonly RoundedCard tabCard = new RoundedCard();

    // Tab 0: Party
    readonly Panel partyTab = new Panel { BackColor = Color.Transparent };
    readonly Label membersHeader = new Label();
    readonly CountBadge membersBadge = new CountBadge();
    readonly Panel membersDivider = new Panel();
    readonly MemberListView membersList = new MemberListView();
    readonly Panel partyActionsBar = new Panel { BackColor = Color.Transparent };
    readonly ModernButton activeCopyCodeBtn = new ModernButton { Text = "Copy code", IconKind = ButtonIcon.Copy, Variant = ButtonVariant.Secondary, CornerRadius = 7 };
    readonly ModernButton activeCopyInviteBtn = new ModernButton { Text = "Invite", IconKind = ButtonIcon.Share, Variant = ButtonVariant.Secondary, CornerRadius = 7 };
    readonly ModernButton leaveBtn = new ModernButton { Text = "Leave", Variant = ButtonVariant.Danger, CornerRadius = 7 };

    // Tab 1: Chat
    readonly Panel chatTab = new Panel { BackColor = Color.Transparent, Visible = false };
    readonly ChatFeedView chatFeed = new ChatFeedView();
    readonly Panel chatChipsRow = new Panel { BackColor = Color.Transparent };
    readonly ModernTextBox chatInput = new ModernTextBox { MaxLength = 400, Placeholder = "Message room… (Enter to send)" };
    readonly ModernButton chatSendBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Send, Variant = ButtonVariant.Primary, CornerRadius = 8 };

    // Tab 2: Activity & Diagnostics
    readonly Panel activityTab = new Panel { BackColor = Color.Transparent, Visible = false };
    readonly RttSparkline sparkline = new RttSparkline();
    readonly Label diagStatsLabel = new Label();
    readonly Label activityHeader = new Label();
    readonly ModernButton clearActivityBtn = new ModernButton { Text = "Clear", IconKind = ButtonIcon.Trash, Variant = ButtonVariant.Ghost, CornerRadius = 6 };
    readonly ActivityLogView activityLog = new ActivityLogView();

    // Tab 3: Local Library & Jump
    readonly Panel libraryTab = new Panel { BackColor = Color.Transparent, Visible = false };
    readonly Label jumpLabel = new Label();
    readonly ModernTextBox jumpBox = new ModernTextBox { MaxLength = 10, Placeholder = "mm:ss or hh:mm:ss" };
    readonly ModernButton jumpBtn = new ModernButton { Text = "Jump", Variant = ButtonVariant.AccentOutline, CornerRadius = 7 };
    readonly Label recentHeader = new Label();
    readonly CountBadge privacyBadge = new CountBadge();
    readonly ModernButton libOpenBtn = new ModernButton { Text = "Open file…", IconKind = ButtonIcon.Open, Variant = ButtonVariant.Secondary, CornerRadius = 7 };
    readonly ModernButton clearRecentBtn = new ModernButton { Text = "Clear", IconKind = ButtonIcon.Trash, Variant = ButtonVariant.Ghost, CornerRadius = 6 };
    readonly RecentFilesView recentFilesView = new RecentFilesView();

    // Settings overlay card
    readonly RoundedCard settingsOverlay = new RoundedCard { Visible = false };
    readonly Label setTitleLabel = new Label();
    readonly ModernButton setCloseBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Close, Variant = ButtonVariant.Ghost, CornerRadius = 6 };
    readonly Label setThemeLabel = new Label();
    readonly Panel themeButtonsRow = new Panel { BackColor = Color.Transparent };
    readonly List<ModernButton> themeButtons = new List<ModernButton>();
    readonly Label setServerLabel = new Label();
    readonly ModernTextBox serverBox = new ModernTextBox { Text = DefaultServer, Placeholder = "host:port" };
    readonly Panel presetRow = new Panel { BackColor = Color.Transparent };
    readonly ToggleSwitch osdToggle = new ToggleSwitch { Text = "Show friend actions in MPC-HC OSD" };
    readonly ToggleSwitch topMostToggle = new ToggleSwitch { Text = "Keep window always on top" };
    readonly ToggleSwitch trayToggle = new ToggleSwitch { Text = "Minimize to system tray" };
    readonly ToggleSwitch confirmLeaveToggle = new ToggleSwitch { Text = "Confirm before leaving party" };
    readonly Label mpcPathLabel = new Label();
    readonly ModernButton locateMpcBtn = new ModernButton { Text = "Locate MPC-HC", Variant = ButtonVariant.Secondary, CornerRadius = 7 };

    // Mini mode bar
    readonly Panel miniPanel = new Panel { BackColor = Color.Transparent, Visible = false };
    readonly ModernButton miniPlayBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Play, Variant = ButtonVariant.Primary, CornerRadius = 8 };
    readonly ModernButton miniBackBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Back10, Variant = ButtonVariant.Ghost, CornerRadius = 7 };
    readonly ModernButton miniFwdBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Forward10, Variant = ButtonVariant.Ghost, CornerRadius = 7 };
    readonly SeekProgressBar miniSeekBar = new SeekProgressBar { Height = 16 };
    readonly Label miniTimeLabel = new Label();
    readonly Label miniStatusLabel = new Label();
    readonly ModernButton miniExpandBtn = new ModernButton { Text = "", IconKind = ButtonIcon.Expand, Variant = ButtonVariant.Secondary, CornerRadius = 7 };

    // Footer + Toast + Tray
    readonly Panel footerDot = new Panel();
    readonly Label statusLabel = new Label();
    readonly Label tlsLabel = new Label();
    readonly ToastBanner toast = new ToastBanner();
    readonly NotifyIcon trayIcon = new NotifyIcon();
    readonly ContextMenuStrip trayMenu = new ContextMenuStrip();
    readonly ContextMenuStrip recentRoomsMenu = new ContextMenuStrip();
    readonly ToolTip tip = new ToolTip { InitialDelay = 300, ReshowDelay = 100 };

    readonly Timer watchdog = new Timer { Interval = 1000, Enabled = true };
    readonly Timer uiTick = new Timer { Interval = 120, Enabled = true };
    readonly Timer toastTimer = new Timer { Interval = 3200 };
    readonly Timer copyTimer = new Timer { Interval = 1800 };

    readonly MpcPlayer player = new MpcPlayer();
    readonly JavaScriptSerializer json = new JavaScriptSerializer();
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly List<string> recentRooms = new List<string>();
    readonly List<string> recentFiles = new List<string>();

    Party party;
    TcpClient connection;
    Stream stream;
    double lastHeard;
    bool joinedPlayer, isEncrypted, hasError, miniMode, settingsOpen, dragHighlight, forceClose, uiJoined;
    bool minimizeToTray, confirmLeave = true, showOsd = true;
    string customMpcPath = "";
    string currentThemeId = "obsidian-amber";
    Size savedNormalSize = new Size(462, 620);
    int unreadChat;
    string baseStatus = "Ready to watch together. Paste a friend's code or share yours.";
    Color baseStatusColor;

    // Mini mode window drag
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

    public MainForm()
    {
        LoadSettings();
        Theme.SetTheme(currentThemeId);
        baseStatusColor = Theme.TextMuted;

        Text = "MPC-HC Watch Party";
        Icon = Theme.CreateAppIcon();
        BackColor = Theme.BgWindow;
        ForeColor = Theme.TextPrimary;
        Font = Theme.FontUI(9f, FontStyle.Regular);
        ClientSize = new Size(456, 468);
        MinimumSize = new Size(420, 468);
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        AllowDrop = true;
        KeyPreview = true;

        BuildControls();
        BuildTray();
        WireEvents();
        ApplyThemeVisuals();
        RefreshMpcStatus();
        UpdateStatusPill();
        SetStatus(baseStatus, Theme.TextMuted);
        LayoutControls();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyTitleBar(Handle);
    }

    void BuildControls()
    {
        // Header
        titleLabel.Text = "Watch Party";
        titleLabel.Font = Theme.FontUI(12.5f, FontStyle.Bold);
        titleLabel.AutoSize = true;
        titleLabel.BackColor = Color.Transparent;

        subtitleLabel.Text = "MPC-HC Sync Companion";
        subtitleLabel.Font = Theme.FontUI(7.75f, FontStyle.Regular);
        subtitleLabel.AutoSize = true;
        subtitleLabel.BackColor = Color.Transparent;

        Controls.AddRange(new Control[] { titleLabel, subtitleLabel, statusPill, cmdBtn, miniBtn, settingsBtn });

        // Idle setup card
        nameLabel.Text = "DISPLAY NAME";
        nameLabel.Font = Theme.FontUI(7.25f, FontStyle.Bold);
        nameLabel.AutoSize = true;
        nameLabel.BackColor = Color.Transparent;

        codeLabel.Text = "PARTY CODE";
        codeLabel.Font = Theme.FontUI(7.25f, FontStyle.Bold);
        codeLabel.AutoSize = true;
        codeLabel.BackColor = Color.Transparent;

        codeBox.InputFont = Theme.FontMono(10.5f, FontStyle.Bold);
        joinBtn.Font = Theme.FontUI(9.75f, FontStyle.Bold);
        shareIdleBtn.Font = Theme.FontUI(8.25f, FontStyle.Regular);

        idleServerLabel.Text = ShortServer() + " ▾";
        idleServerLabel.Font = Theme.FontMono(7.75f, FontStyle.Regular);
        idleServerLabel.TextAlign = ContentAlignment.MiddleRight;
        idleServerLabel.BackColor = Color.Transparent;
        idleServerLabel.Cursor = Cursors.Hand;

        setupCard.Controls.AddRange(new Control[] {
            nameLabel, nameBox, codeLabel, codeBox, copyCodeBtn, newCodeBtn, recentRoomsBtn,
            joinBtn, shareIdleBtn, idleServerLabel
        });

        idleInfoTitle.Text = "BUILT FOR MOVIE NIGHT";
        idleInfoTitle.Font = Theme.FontUI(7.25f, FontStyle.Bold);
        idleInfoTitle.AutoSize = true;
        idleInfoTitle.BackColor = Color.Transparent;

        idleInfoBody.Text = "Live room chat · Ready checks · Drift meter · RTT sparkline · Mini mode · 4 skins · Drag & drop videos";
        idleInfoBody.UseMnemonic = false;
        idleInfoBody.Font = Theme.FontUI(8.1f, FontStyle.Regular);
        idleInfoBody.BackColor = Color.Transparent;

        idleCmdBtn.Font = Theme.FontUI(8.25f, FontStyle.Regular);
        idleOpenBtn.Font = Theme.FontUI(8.25f, FontStyle.Regular);

        idleInfoCard.Controls.AddRange(new Control[] { idleInfoTitle, idleInfoBody, idleCmdBtn, idleOpenBtn });
        idlePanel.Controls.AddRange(new Control[] { setupCard, idleInfoCard });
        Controls.Add(idlePanel);

        // Active: Now Playing card
        playStateLabel.Text = "WAITING FOR VIDEO";
        playStateLabel.Font = Theme.FontUI(7.25f, FontStyle.Bold);
        playStateLabel.AutoEllipsis = true;
        playStateLabel.BackColor = Color.Transparent;

        videoTitleLabel.Text = "Open a video in MPC-HC or drop a file here";
        videoTitleLabel.UseMnemonic = false;
        videoTitleLabel.Font = Theme.FontUI(9f, FontStyle.Bold);
        videoTitleLabel.AutoEllipsis = true;
        videoTitleLabel.BackColor = Color.Transparent;

        timeLabel.Text = "--:-- / --:--";
        timeLabel.Font = Theme.FontMono(8.25f, FontStyle.Bold);
        timeLabel.TextAlign = ContentAlignment.MiddleRight;
        timeLabel.BackColor = Color.Transparent;

        back10Btn.Font = Theme.FontUI(8f, FontStyle.Regular);
        playPauseBtn.Font = Theme.FontUI(8.5f, FontStyle.Bold);
        fwd10Btn.Font = Theme.FontUI(8f, FontStyle.Regular);
        readyBtn.Font = Theme.FontUI(8f, FontStyle.Bold);

        playerCard.Controls.AddRange(new Control[] {
            playStateLabel, timeLabel, videoTitleLabel, seekBar, driftMeter,
            back10Btn, playPauseBtn, fwd10Btn, readyBtn, openVideoBtn, focusMpcBtn
        });

        // Tab 0: Party
        membersHeader.Text = "MEMBERS";
        membersHeader.Font = Theme.FontUI(7.25f, FontStyle.Bold);
        membersHeader.AutoSize = true;
        membersHeader.BackColor = Color.Transparent;
        membersBadge.Text = "0";
        activeCopyCodeBtn.Font = Theme.FontUI(8f, FontStyle.Regular);
        activeCopyInviteBtn.Font = Theme.FontUI(8f, FontStyle.Regular);
        leaveBtn.Font = Theme.FontUI(8.25f, FontStyle.Bold);
        partyActionsBar.Controls.AddRange(new Control[] { activeCopyCodeBtn, activeCopyInviteBtn, leaveBtn });
        partyTab.Controls.AddRange(new Control[] { membersHeader, membersBadge, membersDivider, membersList, partyActionsBar });

        // Tab 1: Chat
        string[] chips = new string[] { "🍿 Ready!", "⏸ Wait a sec", "😂", "👍", "🎬 Start!" };
        for (int i = 0; i < chips.Length; i++)
        {
            string msg = chips[i];
            var chip = new ModernButton { Text = msg, Variant = ButtonVariant.Ghost, CornerRadius = 6, Font = Theme.FontUI(7.6f, FontStyle.Regular) };
            chip.Click += delegate { SendChatMessage(msg); };
            chatChipsRow.Controls.Add(chip);
        }
        chatTab.Controls.AddRange(new Control[] { chatFeed, chatChipsRow, chatInput, chatSendBtn });

        // Tab 2: Activity
        diagStatsLabel.Font = Theme.FontMono(7.5f, FontStyle.Regular);
        diagStatsLabel.BackColor = Color.Transparent;
        diagStatsLabel.AutoEllipsis = true;
        activityHeader.Text = "PARTY TIMELINE";
        activityHeader.Font = Theme.FontUI(7.25f, FontStyle.Bold);
        activityHeader.AutoSize = true;
        activityHeader.BackColor = Color.Transparent;
        clearActivityBtn.Font = Theme.FontUI(7.75f, FontStyle.Regular);
        activityTab.Controls.AddRange(new Control[] { sparkline, diagStatsLabel, activityHeader, clearActivityBtn, activityLog });

        // Tab 3: Library
        jumpLabel.Text = "JUMP TO TIMESTAMP";
        jumpLabel.Font = Theme.FontUI(7.25f, FontStyle.Bold);
        jumpLabel.AutoSize = true;
        jumpLabel.BackColor = Color.Transparent;
        jumpBox.InputFont = Theme.FontMono(9f, FontStyle.Regular);
        jumpBtn.Font = Theme.FontUI(8.25f, FontStyle.Bold);
        recentHeader.Text = "RECENT VIDEOS";
        recentHeader.Font = Theme.FontUI(7.25f, FontStyle.Bold);
        recentHeader.AutoSize = true;
        recentHeader.BackColor = Color.Transparent;
        privacyBadge.Text = "LOCAL ONLY";
        privacyBadge.Size = new Size(74, 18);
        libOpenBtn.Font = Theme.FontUI(8f, FontStyle.Regular);
        clearRecentBtn.Font = Theme.FontUI(7.75f, FontStyle.Regular);
        libraryTab.Controls.AddRange(new Control[] {
            jumpLabel, jumpBox, jumpBtn, recentHeader, privacyBadge, libOpenBtn, clearRecentBtn, recentFilesView
        });

        tabCard.Controls.AddRange(new Control[] { partyTab, chatTab, activityTab, libraryTab });
        activePanel.Controls.AddRange(new Control[] { playerCard, tabs, tabCard });
        Controls.Add(activePanel);

        // Settings overlay
        setTitleLabel.Text = "Settings & Themes";
        setTitleLabel.UseMnemonic = false;
        setTitleLabel.Font = Theme.FontUI(11f, FontStyle.Bold);
        setTitleLabel.AutoSize = true;
        setTitleLabel.BackColor = Color.Transparent;

        setThemeLabel.Text = "CINEMA SKIN";
        setThemeLabel.Font = Theme.FontUI(7.25f, FontStyle.Bold);
        setThemeLabel.AutoSize = true;
        setThemeLabel.BackColor = Color.Transparent;

        for (int i = 0; i < Theme.All.Length; i++)
        {
            var pal = Theme.All[i];
            string shortName = pal.DisplayName.Split(' ')[0];
            var tb = new ModernButton { Text = shortName, Variant = ButtonVariant.Secondary, CornerRadius = 7, Font = Theme.FontUI(7.85f, FontStyle.Bold), Tag = pal.Id };
            tb.Click += delegate
            {
                currentThemeId = pal.Id;
                Theme.SetTheme(pal.Id);
                SaveSettings();
                ShowToast("Theme: " + pal.DisplayName, Theme.Accent);
            };
            themeButtons.Add(tb);
            themeButtonsRow.Controls.Add(tb);
        }

        setServerLabel.Text = "SYNCPLAY SERVER";
        setServerLabel.Font = Theme.FontUI(7.25f, FontStyle.Bold);
        setServerLabel.AutoSize = true;
        setServerLabel.BackColor = Color.Transparent;
        serverBox.InputFont = Theme.FontMono(9f, FontStyle.Regular);

        for (int i = 0; i < ServerPresets.Length; i++)
        {
            string preset = ServerPresets[i];
            string portLabel = ":" + preset.Substring(preset.LastIndexOf(':') + 1);
            var pb = new ModernButton { Text = portLabel, Variant = ButtonVariant.Ghost, CornerRadius = 6, Font = Theme.FontMono(7.5f, FontStyle.Bold) };
            pb.Click += delegate
            {
                if (party != null) { ShowToast("Leave the party to change servers.", Theme.Warning); return; }
                serverBox.Text = preset;
                SaveSettings();
                ShowToast("Server set to " + preset, Theme.Accent);
            };
            presetRow.Controls.Add(pb);
        }

        osdToggle.Checked = showOsd;
        topMostToggle.Checked = TopMost;
        trayToggle.Checked = minimizeToTray;
        confirmLeaveToggle.Checked = confirmLeave;
        mpcPathLabel.Font = Theme.FontUI(8f, FontStyle.Regular);
        mpcPathLabel.BackColor = Color.Transparent;
        mpcPathLabel.AutoEllipsis = true;
        locateMpcBtn.Font = Theme.FontUI(8f, FontStyle.Regular);

        settingsOverlay.Controls.AddRange(new Control[] {
            setTitleLabel, setCloseBtn, setThemeLabel, themeButtonsRow,
            setServerLabel, serverBox, presetRow,
            osdToggle, topMostToggle, trayToggle, confirmLeaveToggle,
            mpcPathLabel, locateMpcBtn
        });
        Controls.Add(settingsOverlay);

        // Mini mode bar
        miniTimeLabel.Font = Theme.FontMono(7.75f, FontStyle.Bold);
        miniTimeLabel.Text = "--:-- / --:--";
        miniTimeLabel.BackColor = Color.Transparent;
        miniTimeLabel.TextAlign = ContentAlignment.MiddleRight;

        miniStatusLabel.Font = Theme.FontUI(7.25f, FontStyle.Bold);
        miniStatusLabel.Text = "OFFLINE";
        miniStatusLabel.BackColor = Color.Transparent;
        miniStatusLabel.AutoEllipsis = true;

        miniPanel.Controls.AddRange(new Control[] {
            miniBackBtn, miniPlayBtn, miniFwdBtn, miniSeekBar, miniStatusLabel, miniTimeLabel, miniExpandBtn
        });
        miniPanel.MouseDown += DragMiniWindow;
        miniStatusLabel.MouseDown += DragMiniWindow;
        miniTimeLabel.MouseDown += DragMiniWindow;
        Controls.Add(miniPanel);

        // Footer
        footerDot.Size = new Size(7, 7);
        footerDot.Paint += delegate(object s, PaintEventArgs pe)
        {
            pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            pe.Graphics.Clear(Theme.BgWindow);
            using (var b = new SolidBrush((Color)(footerDot.Tag ?? Theme.TextMuted)))
                pe.Graphics.FillEllipse(b, 0, 0, 6, 6);
        };
        statusLabel.Font = Theme.FontUI(8f, FontStyle.Regular);
        statusLabel.UseMnemonic = false;
        statusLabel.BackColor = Color.Transparent;
        statusLabel.AutoEllipsis = true;

        tlsLabel.Font = Theme.FontUI(7.15f, FontStyle.Bold);
        tlsLabel.TextAlign = ContentAlignment.MiddleRight;
        tlsLabel.BackColor = Color.Transparent;

        Controls.AddRange(new Control[] { footerDot, statusLabel, tlsLabel, toast });

        // Tooltips
        tip.SetToolTip(cmdBtn, "Command Palette (Ctrl+K)");
        tip.SetToolTip(miniBtn, "Compact Mini-Mode (Alt+M)");
        tip.SetToolTip(settingsBtn, "Settings & Themes (Ctrl+,)");
        tip.SetToolTip(copyCodeBtn, "Copy party code (Alt+C)");
        tip.SetToolTip(newCodeBtn, "Generate fresh party code");
        tip.SetToolTip(recentRoomsBtn, "Recent party codes");
        tip.SetToolTip(back10Btn, "Seek back 10s (Alt+Left)");
        tip.SetToolTip(fwd10Btn, "Seek forward 10s (Alt+Right)");
        tip.SetToolTip(playPauseBtn, "Play / Pause (Alt+P)");
        tip.SetToolTip(readyBtn, "Toggle Ready state (Alt+R)");
        tip.SetToolTip(openVideoBtn, "Open video in MPC-HC");
        tip.SetToolTip(focusMpcBtn, "Focus MPC-HC window");
        tip.SetToolTip(miniExpandBtn, "Expand window (Alt+M)");
    }

    void BuildTray()
    {
        trayIcon.Icon = Icon;
        trayIcon.Text = "MPC-HC Watch Party";
        trayIcon.Visible = true;
        trayMenu.Items.Add("Show Watch Party", null, delegate { RestoreFromTray(); });
        trayMenu.Items.Add("Play / Pause", null, delegate { TogglePlayPause(); });
        trayMenu.Items.Add("Toggle Ready", null, delegate { ToggleReady(); });
        trayMenu.Items.Add("Copy Party Code", null, delegate { CopyCode(copyCodeBtn); });
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Quit", null, delegate { forceClose = true; Close(); });
        trayIcon.ContextMenuStrip = trayMenu;
        trayIcon.DoubleClick += delegate { RestoreFromTray(); };
    }

    void WireEvents()
    {
        Theme.ThemeChanged += delegate { ApplyThemeVisuals(); };

        cmdBtn.Click += delegate { OpenCommandPalette(); };
        idleCmdBtn.Click += delegate { OpenCommandPalette(); };
        miniBtn.Click += delegate { SetMiniMode(true); };
        miniExpandBtn.Click += delegate { SetMiniMode(false); };
        settingsBtn.Click += delegate { ToggleSettings(!settingsOpen); };
        setCloseBtn.Click += delegate { ToggleSettings(false); };
        idleServerLabel.Click += delegate { ToggleSettings(true); };

        copyCodeBtn.Click += delegate { CopyCode(copyCodeBtn); };
        activeCopyCodeBtn.Click += delegate { CopyCode(activeCopyCodeBtn); };
        shareIdleBtn.Click += delegate { CopyInvite(); };
        activeCopyInviteBtn.Click += delegate { CopyInvite(); };
        newCodeBtn.Click += delegate
        {
            if (party != null) return;
            codeBox.Text = NewCode();
            ShowToast("Fresh party code ready.", Theme.Accent);
        };
        recentRoomsBtn.Click += delegate { ShowRecentRoomsMenu(); };

        joinBtn.Click += delegate { if (party == null) Join(); };
        leaveBtn.Click += delegate { RequestLeave(); };
        idleOpenBtn.Click += delegate { OpenVideoDialog(); };
        openVideoBtn.Click += delegate { OpenVideoDialog(); };
        libOpenBtn.Click += delegate { OpenVideoDialog(); };
        focusMpcBtn.Click += delegate { if (player.Running) player.FocusWindow(); };

        playPauseBtn.Click += delegate { TogglePlayPause(); };
        miniPlayBtn.Click += delegate { TogglePlayPause(); };
        back10Btn.Click += delegate { NudgeSeek(-10); };
        miniBackBtn.Click += delegate { NudgeSeek(-10); };
        fwd10Btn.Click += delegate { NudgeSeek(10); };
        miniFwdBtn.Click += delegate { NudgeSeek(10); };
        readyBtn.Click += delegate { ToggleReady(); };
        seekBar.SeekRequested += delegate(double s) { SeekTo(s); };
        miniSeekBar.SeekRequested += delegate(double s) { SeekTo(s); };

        tabs.SelectedChanged += delegate(int idx)
        {
            partyTab.Visible = idx == 0;
            chatTab.Visible = idx == 1;
            activityTab.Visible = idx == 2;
            libraryTab.Visible = idx == 3;
            if (idx == 1) { unreadChat = 0; tabs.SetBadge(1, false); chatFeed.ScrollToBottom(); }
            if (idx == 2) RefreshDiagnostics();
            if (idx == 3) recentFilesView.SetFiles(recentFiles);
        };

        chatSendBtn.Click += delegate { SendChatFromInput(); };
        chatInput.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; SendChatFromInput(); }
        };

        clearActivityBtn.Click += delegate { activityLog.Clear(); ShowToast("Timeline cleared.", Theme.TextSecondary); };
        clearRecentBtn.Click += delegate
        {
            recentFiles.Clear();
            recentFilesView.SetFiles(recentFiles);
            SaveSettings();
            ShowToast("Recent local videos cleared.", Theme.TextSecondary);
        };
        recentFilesView.FileClicked += delegate(string path) { OpenSpecificFile(path); };
        jumpBtn.Click += delegate { JumpToEnteredTime(); };
        jumpBox.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; JumpToEnteredTime(); }
        };

        serverBox.TextChanged += delegate { idleServerLabel.Text = ShortServer() + " ▾"; };
        osdToggle.CheckedChanged += delegate { showOsd = player.ShowOsd = osdToggle.Checked; SaveSettings(); };
        topMostToggle.CheckedChanged += delegate { if (!miniMode) TopMost = topMostToggle.Checked; SaveSettings(); };
        trayToggle.CheckedChanged += delegate { minimizeToTray = trayToggle.Checked; SaveSettings(); };
        confirmLeaveToggle.CheckedChanged += delegate { confirmLeave = confirmLeaveToggle.Checked; SaveSettings(); };
        locateMpcBtn.Click += delegate { BrowseForMpc(); };

        KeyEventHandler enterJoin = delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && party == null && !settingsOpen)
            {
                e.SuppressKeyPress = true;
                Join();
            }
        };
        nameBox.KeyDown += enterJoin;
        codeBox.KeyDown += enterJoin;

        // Drag and drop video files
        DragEnter += delegate(object s, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
                dragHighlight = true;
                playerCard.BorderColor = Theme.Accent;
                setupCard.BorderColor = Theme.Accent;
                tabCard.BorderColor = Theme.Accent;
            }
            else e.Effect = DragDropEffects.None;
        };
        DragLeave += delegate { ClearDragHighlight(); };
        DragDrop += delegate(object s, DragEventArgs e)
        {
            ClearDragHighlight();
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0 && File.Exists(files[0]))
                OpenSpecificFile(files[0]);
        };

        Resize += delegate
        {
            if (!miniMode && minimizeToTray && WindowState == FormWindowState.Minimized)
            {
                Hide();
                ShowTrayTip("Still running in the system tray.");
            }
            LayoutControls();
        };

        FormClosing += delegate(object s, FormClosingEventArgs e)
        {
            if (!forceClose && minimizeToTray && party != null)
            {
                e.Cancel = true;
                Hide();
                ShowTrayTip("Watch party stays active in the tray.");
                return;
            }
            SaveSettings();
            if (party != null) LeaveParty("", Theme.TextSecondary);
            trayIcon.Visible = false;
        };

        watchdog.Tick += delegate { CheckAlive(); };
        uiTick.Tick += delegate
        {
            statusPill.TickPulse();
            RefreshLivePlayback();
        };
        toastTimer.Tick += delegate { toastTimer.Stop(); toast.Visible = false; };
        copyTimer.Tick += delegate
        {
            copyTimer.Stop();
            copyCodeBtn.Text = "Copy"; copyCodeBtn.IconKind = ButtonIcon.Copy; copyCodeBtn.Variant = ButtonVariant.Secondary;
            activeCopyCodeBtn.Text = "Copy code"; activeCopyCodeBtn.IconKind = ButtonIcon.Copy; activeCopyCodeBtn.Variant = ButtonVariant.Secondary;
        };

        player.FileOpened += delegate
        {
            if (party != null) party.FileOpened();
            RefreshLivePlayback();
            ShowMembers();
        };
        player.FileClosed += delegate
        {
            if (party != null) party.FileClosed();
            RefreshLivePlayback();
            ShowMembers();
        };
        player.PlayStateChanged += delegate
        {
            if (party != null) party.PlayStateChanged();
            RefreshLivePlayback();
        };
        player.Seeked += delegate(double pos)
        {
            if (party != null) party.Seeked(pos);
            RefreshLivePlayback();
        };
        player.ReachedEnd += delegate
        {
            if (party != null) party.ReachedEnd();
            RefreshLivePlayback();
        };
        player.Closed += delegate
        {
            if (party != null) LeaveParty("MPC-HC was closed.", Theme.Warning);
        };
    }

    void ClearDragHighlight()
    {
        if (!dragHighlight) return;
        dragHighlight = false;
        playerCard.ResetColors();
        setupCard.ResetColors();
        tabCard.ResetColors();
    }

    void ApplyThemeVisuals()
    {
        BackColor = Theme.BgWindow;
        ForeColor = Theme.TextPrimary;
        Icon = Theme.CreateAppIcon();
        trayIcon.Icon = Icon;
        if (IsHandleCreated) Theme.ApplyTitleBar(Handle);

        titleLabel.ForeColor = Theme.TextPrimary;
        subtitleLabel.ForeColor = Theme.TextMuted;
        nameLabel.ForeColor = Theme.TextMuted;
        codeLabel.ForeColor = Theme.TextMuted;
        idleServerLabel.ForeColor = Theme.TextMuted;
        idleInfoTitle.ForeColor = Theme.Accent;
        idleInfoBody.ForeColor = Theme.TextSecondary;
        videoTitleLabel.ForeColor = Theme.TextPrimary;
        timeLabel.ForeColor = Theme.TextSecondary;
        membersHeader.ForeColor = Theme.TextMuted;
        membersDivider.BackColor = Theme.BorderSubtle;
        diagStatsLabel.ForeColor = Theme.TextSecondary;
        activityHeader.ForeColor = Theme.TextMuted;
        jumpLabel.ForeColor = Theme.TextMuted;
        recentHeader.ForeColor = Theme.TextMuted;
        setTitleLabel.ForeColor = Theme.TextPrimary;
        setThemeLabel.ForeColor = Theme.TextMuted;
        setServerLabel.ForeColor = Theme.TextMuted;
        miniTimeLabel.ForeColor = Theme.TextSecondary;
        statusLabel.ForeColor = Theme.TextSecondary;

        for (int i = 0; i < themeButtons.Count; i++)
        {
            string id = themeButtons[i].Tag as string;
            themeButtons[i].Variant = string.Equals(id, Theme.Current.Id, StringComparison.OrdinalIgnoreCase)
                ? ButtonVariant.Primary : ButtonVariant.Secondary;
        }
        RefreshMpcStatus();
        UpdateStatusPill();
        Invalidate(true);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.K)) { OpenCommandPalette(); return true; }
        if (keyData == (Keys.Control | Keys.Oemcomma)) { ToggleSettings(!settingsOpen); return true; }
        if (keyData == (Keys.Alt | Keys.M) && party != null) { SetMiniMode(!miniMode); return true; }
        if (keyData == (Keys.Alt | Keys.P) && party != null) { TogglePlayPause(); return true; }
        if (keyData == (Keys.Alt | Keys.R) && party != null) { ToggleReady(); return true; }
        if (keyData == (Keys.Alt | Keys.C)) { CopyCode(party == null ? copyCodeBtn : activeCopyCodeBtn); return true; }
        if (keyData == (Keys.Alt | Keys.Left) && party != null) { NudgeSeek(-10); return true; }
        if (keyData == (Keys.Alt | Keys.Right) && party != null) { NudgeSeek(10); return true; }
        if (keyData == (Keys.Control | Keys.D1) && party != null) { tabs.SelectedIndex = 0; return true; }
        if (keyData == (Keys.Control | Keys.D2) && party != null) { tabs.SelectedIndex = 1; return true; }
        if (keyData == (Keys.Control | Keys.D3) && party != null) { tabs.SelectedIndex = 2; return true; }
        if (keyData == (Keys.Control | Keys.D4) && party != null) { tabs.SelectedIndex = 3; return true; }
        if (keyData == Keys.Escape && settingsOpen) { ToggleSettings(false); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (miniMode)
        {
            Theme.SetupGraphics(e.Graphics);
            Theme.DrawRounded(e.Graphics, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10f, Color.FromArgb(95, Theme.Accent), 1f);
            return;
        }
        var g = e.Graphics;
        Theme.SetupGraphics(g);
        var logoRect = new RectangleF(18f, 16f, 32f, 32f);
        using (var path = Theme.RoundedRect(logoRect, 9f))
        using (var bg = new System.Drawing.Drawing2D.LinearGradientBrush(
            new Rectangle(18, 16, 32, 32), Theme.AccentHover, Theme.AccentPressed, 45f))
            g.FillPath(bg, path);
        using (var ink = new SolidBrush(Theme.AccentText))
            g.FillPolygon(ink, new PointF[] {
                new PointF(30.5f, 25f), new PointF(40.5f, 32f), new PointF(30.5f, 39f)
            });
    }

    void DragMiniWindow(object sender, MouseEventArgs e)
    {
        if (miniMode && e.Button == MouseButtons.Left)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xA1 /* WM_NCLBUTTONDOWN */, 0x2 /* HTCAPTION */, 0);
        }
    }

    void SetMiniMode(bool enable)
    {
        if (miniMode == enable) return;
        miniMode = enable;
        if (enable)
        {
            savedNormalSize = Size;
            ToggleSettings(false);
            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            MinimumSize = new Size(340, 62);
            Size = new Size(444, 66);
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            TopMost = topMostToggle.Checked;
            MinimumSize = new Size(420, uiJoined ? 580 : 468);
            Size = savedNormalSize;
        }
        bool showFull = !enable;
        titleLabel.Visible = subtitleLabel.Visible = statusPill.Visible = cmdBtn.Visible = miniBtn.Visible = settingsBtn.Visible = showFull;
        footerDot.Visible = statusLabel.Visible = tlsLabel.Visible = showFull;
        idlePanel.Visible = showFull && !uiJoined && !settingsOpen;
        activePanel.Visible = showFull && uiJoined && !settingsOpen;
        miniPanel.Visible = enable;
        LayoutControls();
        Invalidate();
    }

    void ToggleSettings(bool open)
    {
        settingsOpen = open;
        settingsOverlay.Visible = open;
        if (!miniMode)
        {
            idlePanel.Visible = !open && !uiJoined;
            activePanel.Visible = !open && uiJoined;
        }
        if (open)
        {
            RefreshMpcStatus();
            settingsOverlay.BringToFront();
            LayoutControls();
        }
    }

    void LayoutControls()
    {
        if (ClientSize.Width < 100 || ClientSize.Height < 40) return;

        if (miniMode)
        {
            miniPanel.Bounds = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height);
            int yMid = (ClientSize.Height - 30) / 2;
            miniBackBtn.Bounds = new Rectangle(10, yMid, 28, 30);
            miniPlayBtn.Bounds = new Rectangle(42, yMid, 34, 30);
            miniFwdBtn.Bounds = new Rectangle(80, yMid, 28, 30);
            miniExpandBtn.Bounds = new Rectangle(ClientSize.Width - 40, yMid, 30, 30);
            int midX = 118;
            int midW = Math.Max(80, miniExpandBtn.Left - midX - 10);
            miniStatusLabel.Bounds = new Rectangle(midX + 2, 11, Math.Max(40, midW - 96), 16);
            miniTimeLabel.Bounds = new Rectangle(midX + midW - 94, 11, 92, 16);
            miniSeekBar.Bounds = new Rectangle(midX - 4, 30, midW + 8, 18);
            return;
        }

        int pad = 18;
        int innerW = ClientSize.Width - pad * 2;
        int cardPad = 16;
        int cw = innerW - cardPad * 2;

        // Header
        titleLabel.Location = new Point(pad + 42, 12);
        subtitleLabel.Location = new Point(pad + 43, 34);
        settingsBtn.Bounds = new Rectangle(ClientSize.Width - pad - 30, 17, 30, 30);
        miniBtn.Bounds = new Rectangle(settingsBtn.Left - 32, 17, 30, 30);
        cmdBtn.Bounds = new Rectangle(miniBtn.Left - 32, 17, 30, 30);
        statusPill.Location = new Point(cmdBtn.Left - statusPill.Width - 8, 20);
        miniBtn.Enabled = party != null;

        // Footer
        int footerH = 26;
        int footerY = ClientSize.Height - footerH - 4;
        footerDot.Location = new Point(pad + 2, footerY + 9);
        int tlsW = string.IsNullOrEmpty(tlsLabel.Text) ? 0 : 94;
        tlsLabel.Bounds = new Rectangle(ClientSize.Width - pad - tlsW, footerY, tlsW, footerH);
        statusLabel.Bounds = new Rectangle(pad + 14, footerY + 5, Math.Max(60, innerW - tlsW - 18), 18);

        int topY = 62;
        int availH = Math.Max(200, footerY - topY - 6);

        // Idle layout
        idlePanel.Bounds = new Rectangle(pad, topY, innerW, availH);
        setupCard.Bounds = new Rectangle(0, 0, innerW, 224);
        nameLabel.Location = new Point(cardPad, 16);
        nameBox.Bounds = new Rectangle(cardPad, 32, cw, 34);
        codeLabel.Location = new Point(cardPad, 78);
        int btnSq = 34, copyW = 76, gap = 6;
        codeBox.Bounds = new Rectangle(cardPad, 94, cw - copyW - btnSq * 2 - gap * 3, 34);
        copyCodeBtn.Bounds = new Rectangle(codeBox.Right + gap, 94, copyW, 34);
        newCodeBtn.Bounds = new Rectangle(copyCodeBtn.Right + gap, 94, btnSq, 34);
        recentRoomsBtn.Bounds = new Rectangle(newCodeBtn.Right + gap, 94, btnSq, 34);
        joinBtn.Bounds = new Rectangle(cardPad, 142, cw, 40);
        shareIdleBtn.Bounds = new Rectangle(cardPad - 8, 189, 130, 24);
        idleServerLabel.Bounds = new Rectangle(shareIdleBtn.Right + 6, 189, Math.Max(40, cw - shareIdleBtn.Width + 4), 24);

        idleInfoCard.Bounds = new Rectangle(0, 238, innerW, Math.Max(110, availH - 238));
        idleInfoTitle.Location = new Point(cardPad, 16);
        idleInfoBody.Bounds = new Rectangle(cardPad, 34, cw, 42);
        int halfW = (cw - 8) / 2;
        idleCmdBtn.Bounds = new Rectangle(cardPad, idleInfoCard.Height - 48, halfW, 32);
        idleOpenBtn.Bounds = new Rectangle(cardPad + halfW + 8, idleInfoCard.Height - 48, cw - halfW - 8, 32);

        // Active layout
        activePanel.Bounds = new Rectangle(pad, topY, innerW, availH);
        int pcH = 122;
        playerCard.Bounds = new Rectangle(0, 0, innerW, pcH);
        playStateLabel.Bounds = new Rectangle(cardPad, 11, cw - 114, 15);
        timeLabel.Bounds = new Rectangle(cardPad + cw - 112, 10, 112, 16);
        videoTitleLabel.Bounds = new Rectangle(cardPad, 27, cw, 19);
        seekBar.Bounds = new Rectangle(cardPad - 5, 45, cw + 10, 26);
        driftMeter.Bounds = new Rectangle(cardPad, 68, cw, 16);

        int by = 86, bh = 28;
        back10Btn.Bounds = new Rectangle(cardPad, by, 52, bh);
        playPauseBtn.Bounds = new Rectangle(back10Btn.Right + 5, by, 72, bh);
        fwd10Btn.Bounds = new Rectangle(playPauseBtn.Right + 5, by, 52, bh);
        focusMpcBtn.Bounds = new Rectangle(cardPad + cw - 30, by, 30, bh);
        openVideoBtn.Bounds = new Rectangle(focusMpcBtn.Left - 35, by, 30, bh);
        readyBtn.Bounds = new Rectangle(openVideoBtn.Left - 72, by, 67, bh);

        tabs.Bounds = new Rectangle(0, pcH + 10, innerW, 32);
        int tcY = pcH + 50;
        int tcH = Math.Max(160, availH - tcY);
        tabCard.Bounds = new Rectangle(0, tcY, innerW, tcH);
        Rectangle tabRect = new Rectangle(0, 0, innerW, tcH);
        partyTab.Bounds = tabRect; chatTab.Bounds = tabRect; activityTab.Bounds = tabRect; libraryTab.Bounds = tabRect;

        // Tab 0: Party
        membersHeader.Location = new Point(cardPad, 12);
        membersBadge.Bounds = new Rectangle(innerW - cardPad - 32, 9, 32, 18);
        membersDivider.Bounds = new Rectangle(1, 33, innerW - 2, 1);
        partyActionsBar.Bounds = new Rectangle(cardPad, tcH - 42, cw, 30);
        int actLeaveW = 78;
        leaveBtn.Bounds = new Rectangle(cw - actLeaveW, 0, actLeaveW, 30);
        activeCopyCodeBtn.Bounds = new Rectangle(0, 0, 96, 30);
        activeCopyInviteBtn.Bounds = new Rectangle(102, 0, 74, 30);
        membersList.Bounds = new Rectangle(6, 36, innerW - 12, Math.Max(40, tcH - 84));

        // Tab 1: Chat
        chatInput.Bounds = new Rectangle(12, tcH - 44, innerW - 64, 32);
        chatSendBtn.Bounds = new Rectangle(chatInput.Right + 6, tcH - 44, 34, 32);
        chatChipsRow.Bounds = new Rectangle(10, tcH - 72, innerW - 20, 24);
        int cx = 0;
        foreach (Control c in chatChipsRow.Controls)
        {
            Size sz = TextRenderer.MeasureText(c.Text, c.Font, new Size(120, 22), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            int w = sz.Width + 14;
            c.Bounds = new Rectangle(cx, 0, w, 22);
            cx += w + 4;
        }
        chatFeed.Bounds = new Rectangle(4, 6, innerW - 8, Math.Max(40, tcH - 82));

        // Tab 2: Activity
        sparkline.Bounds = new Rectangle(cardPad, 12, cw, 68);
        diagStatsLabel.Bounds = new Rectangle(cardPad, 86, cw, 18);
        activityHeader.Location = new Point(cardPad, 112);
        clearActivityBtn.Bounds = new Rectangle(innerW - cardPad - 58, 108, 58, 22);
        activityLog.Bounds = new Rectangle(8, 134, innerW - 16, Math.Max(40, tcH - 142));

        // Tab 3: Library
        jumpLabel.Location = new Point(cardPad, 14);
        jumpBox.Bounds = new Rectangle(cardPad, 30, cw - 74, 32);
        jumpBtn.Bounds = new Rectangle(jumpBox.Right + 6, 30, 68, 32);
        recentHeader.Location = new Point(cardPad, 78);
        privacyBadge.Bounds = new Rectangle(cardPad + 92, 74, 72, 18);
        clearRecentBtn.Bounds = new Rectangle(innerW - cardPad - 54, 72, 54, 22);
        libOpenBtn.Bounds = new Rectangle(cardPad, tcH - 42, cw, 30);
        recentFilesView.Bounds = new Rectangle(8, 98, innerW - 16, Math.Max(40, tcH - 148));

        // Settings overlay
        int soH = 382;
        settingsOverlay.Bounds = new Rectangle(pad, topY, innerW, Math.Max(soH, availH));
        setTitleLabel.Location = new Point(cardPad, 14);
        setCloseBtn.Bounds = new Rectangle(innerW - cardPad - 28, 10, 28, 28);
        setThemeLabel.Location = new Point(cardPad, 48);
        themeButtonsRow.Bounds = new Rectangle(cardPad, 66, cw, 30);
        int tbW = (cw - (themeButtons.Count - 1) * 6) / themeButtons.Count;
        for (int i = 0; i < themeButtons.Count; i++)
            themeButtons[i].Bounds = new Rectangle(i * (tbW + 6), 0, tbW, 30);

        setServerLabel.Location = new Point(cardPad, 108);
        serverBox.Bounds = new Rectangle(cardPad, 124, cw, 32);
        presetRow.Bounds = new Rectangle(cardPad, 160, cw, 24);
        int px = 0;
        foreach (Control pb in presetRow.Controls)
        {
            int pw = (cw - (presetRow.Controls.Count - 1) * 4) / presetRow.Controls.Count;
            pb.Bounds = new Rectangle(px, 0, pw, 22);
            px += pw + 4;
        }
        osdToggle.Bounds = new Rectangle(cardPad, 196, cw, 26);
        topMostToggle.Bounds = new Rectangle(cardPad, 226, cw, 26);
        trayToggle.Bounds = new Rectangle(cardPad, 256, cw, 26);
        confirmLeaveToggle.Bounds = new Rectangle(cardPad, 286, cw, 26);
        mpcPathLabel.Bounds = new Rectangle(cardPad, 324, cw - 110, 24);
        locateMpcBtn.Bounds = new Rectangle(innerW - cardPad - 104, 322, 104, 28);

        // Floating Toast overlay (top-anchored below header for clean visibility)
        toast.Bounds = new Rectangle(pad, topY + 6, innerW, 34);
    }

    void OpenCommandPalette()
    {
        var cmds = new List<PaletteCommand>();
        if (party != null)
        {
            cmds.Add(new PaletteCommand { Title = player.Paused ? "Play playback" : "Pause playback", Category = "Playback", Shortcut = "Alt+P", Run = TogglePlayPause });
            cmds.Add(new PaletteCommand { Title = "Seek forward 10 seconds", Category = "Playback", Shortcut = "Alt+→", Run = delegate { NudgeSeek(10); } });
            cmds.Add(new PaletteCommand { Title = "Seek back 10 seconds", Category = "Playback", Shortcut = "Alt+←", Run = delegate { NudgeSeek(-10); } });
            cmds.Add(new PaletteCommand { Title = "Seek forward 30 seconds", Category = "Playback", Shortcut = "", Run = delegate { NudgeSeek(30); } });
            cmds.Add(new PaletteCommand { Title = "Seek back 30 seconds", Category = "Playback", Shortcut = "", Run = delegate { NudgeSeek(-30); } });
            cmds.Add(new PaletteCommand { Title = party.IsReady ? "Mark as Not Ready" : "Mark as Ready", Category = "Party", Shortcut = "Alt+R", Run = ToggleReady });
            cmds.Add(new PaletteCommand { Title = miniMode ? "Exit Mini-Mode" : "Switch to Mini-Mode", Category = "Window", Shortcut = "Alt+M", Run = delegate { SetMiniMode(!miniMode); } });
            cmds.Add(new PaletteCommand { Title = "Tab: Party Members", Category = "Navigation", Shortcut = "Ctrl+1", Run = delegate { tabs.SelectedIndex = 0; } });
            cmds.Add(new PaletteCommand { Title = "Tab: Live Chat", Category = "Navigation", Shortcut = "Ctrl+2", Run = delegate { tabs.SelectedIndex = 1; } });
            cmds.Add(new PaletteCommand { Title = "Tab: Activity & Diagnostics", Category = "Navigation", Shortcut = "Ctrl+3", Run = delegate { tabs.SelectedIndex = 2; } });
            cmds.Add(new PaletteCommand { Title = "Tab: Local Library", Category = "Navigation", Shortcut = "Ctrl+4", Run = delegate { tabs.SelectedIndex = 3; } });
            cmds.Add(new PaletteCommand { Title = "Bring MPC-HC to Front", Category = "Player", Shortcut = "", Run = delegate { if (player.Running) player.FocusWindow(); } });
            cmds.Add(new PaletteCommand { Title = "Leave Watch Party", Category = "Party", Shortcut = "", Run = RequestLeave });
        }
        else
        {
            cmds.Add(new PaletteCommand { Title = "Join Watch Party", Category = "Party", Shortcut = "Enter", Run = Join });
            cmds.Add(new PaletteCommand { Title = "Generate New Party Code", Category = "Party", Shortcut = "", Run = delegate { codeBox.Text = NewCode(); ShowToast("Fresh code generated.", Theme.Accent); } });
        }
        cmds.Add(new PaletteCommand { Title = "Open Video File…", Category = "Player", Shortcut = "", Run = OpenVideoDialog });
        cmds.Add(new PaletteCommand { Title = "Copy Party Code", Category = "Share", Shortcut = "Alt+C", Run = delegate { CopyCode(party == null ? copyCodeBtn : activeCopyCodeBtn); } });
        cmds.Add(new PaletteCommand { Title = "Copy Full Invite Text", Category = "Share", Shortcut = "", Run = CopyInvite });
        cmds.Add(new PaletteCommand { Title = settingsOpen ? "Close Settings" : "Open Settings & Themes", Category = "Window", Shortcut = "Ctrl+,", Run = delegate { ToggleSettings(!settingsOpen); } });
        cmds.Add(new PaletteCommand { Title = TopMost ? "Disable Always on Top" : "Enable Always on Top", Category = "Window", Shortcut = "", Run = delegate { topMostToggle.Checked = !topMostToggle.Checked; } });
        for (int i = 0; i < Theme.All.Length; i++)
        {
            var pal = Theme.All[i];
            cmds.Add(new PaletteCommand { Title = "Theme: " + pal.DisplayName, Category = "Cinema Skin", Shortcut = "", Run = delegate { currentThemeId = pal.Id; Theme.SetTheme(pal.Id); SaveSettings(); ShowToast("Theme: " + pal.DisplayName, Theme.Accent); } });
        }

        using (var palForm = new CommandPaletteForm(cmds))
        {
            if (palForm.ShowDialog(this) == DialogResult.OK)
                palForm.ExecutePending();
        }
    }

    string ShortServer()
    {
        string s = serverBox.Text.Trim();
        return string.IsNullOrEmpty(s) ? DefaultServer : s;
    }

    void CopyCode(ModernButton source)
    {
        string text = codeBox.Text.Trim();
        if (text == "") return;
        Clipboard.SetText(text);
        source.Text = "Copied";
        source.IconKind = ButtonIcon.Check;
        source.Variant = ButtonVariant.Success;
        copyTimer.Stop();
        copyTimer.Start();
        ShowToast("Party code copied to clipboard.", Theme.Success);
    }

    void CopyInvite()
    {
        string code = codeBox.Text.Trim();
        if (code == "") return;
        string srv = ShortServer();
        string invite = "Join my MPC-HC Watch Party!\r\nParty code: " + code + "\r\nServer: " + srv + "\r\n(Works with MPC-HC Watch Party & Syncplay)";
        Clipboard.SetText(invite);
        ShowToast("Full invite message copied!", Theme.Success);
    }

    void ShowRecentRoomsMenu()
    {
        recentRoomsMenu.Items.Clear();
        if (recentRooms.Count == 0)
            recentRoomsMenu.Items.Add("No recent rooms yet").Enabled = false;
        else
            for (int i = 0; i < recentRooms.Count; i++)
            {
                string r = recentRooms[i];
                recentRoomsMenu.Items.Add(r, null, delegate { codeBox.Text = r; ShowToast("Loaded room " + r, Theme.Accent); });
            }
        recentRoomsMenu.Show(recentRoomsBtn, new Point(0, recentRoomsBtn.Height + 2));
    }

    void SendChatFromInput()
    {
        string text = chatInput.Text.Trim();
        if (text.Length == 0) return;
        chatInput.Text = "";
        SendChatMessage(text);
    }

    void SendChatMessage(string text)
    {
        if (party == null || !party.Connected)
        {
            ShowToast("Wait until connected to send chat.", Theme.Warning);
            return;
        }
        party.SendChat(text);
        chatFeed.Add(new ChatMessage { Sender = party.Name, Text = text, Time = DateTime.Now.ToString("HH:mm"), IsSelf = true });
    }

    void ToggleReady()
    {
        if (party == null) return;
        party.SetReady(!party.IsReady);
        readyBtn.Variant = party.IsReady ? ButtonVariant.Success : ButtonVariant.Secondary;
        readyBtn.Text = "Ready";
        ShowToast(party.IsReady ? "Marked as ready!" : "Marked as not ready.", party.IsReady ? Theme.Success : Theme.Warning);
    }

    void TogglePlayPause()
    {
        if (party == null || !player.Running || !player.HasFile) return;
        player.SetPaused(!player.Paused);
    }

    void NudgeSeek(double delta)
    {
        if (party == null || !player.Running || !player.HasFile) return;
        double target = player.GetPosition() + delta;
        if (target < 0) target = 0;
        if (player.Duration > 0 && target > player.Duration) target = player.Duration;
        player.Seek(target);
    }

    void SeekTo(double seconds)
    {
        if (party == null || !player.Running || !player.HasFile) return;
        player.Seek(seconds);
    }

    void JumpToEnteredTime()
    {
        if (!player.Running || !player.HasFile)
        {
            ShowToast("Open a video first to jump.", Theme.Warning);
            return;
        }
        string raw = jumpBox.Text.Trim();
        double seconds;
        if (!TryParseTimestamp(raw, out seconds))
        {
            ShowToast("Use mm:ss, hh:mm:ss, or seconds.", Theme.Warning);
            return;
        }
        if (player.Duration > 0 && seconds > player.Duration) seconds = player.Duration;
        player.Seek(seconds);
        jumpBox.Text = "";
        ShowToast("Jumped to " + Party.FormatTime(seconds), Theme.Accent);
    }

    static bool TryParseTimestamp(string raw, out double seconds)
    {
        seconds = 0;
        if (string.IsNullOrEmpty(raw)) return false;
        string[] parts = raw.Split(':');
        if (parts.Length == 1) return double.TryParse(parts[0], out seconds) && seconds >= 0;
        if (parts.Length == 2)
        {
            double m, s;
            if (double.TryParse(parts[0], out m) && double.TryParse(parts[1], out s) && m >= 0 && s >= 0 && s < 60)
            { seconds = m * 60 + s; return true; }
        }
        if (parts.Length == 3)
        {
            double h, m, s;
            if (double.TryParse(parts[0], out h) && double.TryParse(parts[1], out m) && double.TryParse(parts[2], out s) && h >= 0 && m >= 0 && m < 60 && s >= 0 && s < 60)
            { seconds = h * 3600 + m * 60 + s; return true; }
        }
        return false;
    }

    void OpenVideoDialog()
    {
        using (var dialog = new OpenFileDialog
        {
            Title = "Open video in MPC-HC",
            Filter = "Video files|*.mkv;*.mp4;*.avi;*.mov;*.webm;*.m4v;*.wmv;*.flv;*.ts|All files|*.*"
        })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            OpenSpecificFile(dialog.FileName);
        }
    }

    void OpenSpecificFile(string path)
    {
        if (!File.Exists(path))
        {
            ShowToast("File not found on disk.", Theme.Danger);
            return;
        }
        if (!player.Running && !StartPlayer()) return;
        player.OpenFile(path);
        recentFiles.RemoveAll(delegate(string x) { return string.Equals(x, path, StringComparison.OrdinalIgnoreCase); });
        recentFiles.Insert(0, path);
        if (recentFiles.Count > 12) recentFiles.RemoveAt(recentFiles.Count - 1);
        recentFilesView.SetFiles(recentFiles);
        SaveSettings();
        ShowToast("Opened " + Path.GetFileName(path), Theme.Success);
    }

    void BrowseForMpc()
    {
        using (var dialog = new OpenFileDialog { Title = "Where is MPC-HC?", Filter = "MPC-HC|mpc-hc*.exe|Executables|*.exe" })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            customMpcPath = dialog.FileName;
            SaveSettings();
            RefreshMpcStatus();
            ShowToast("MPC-HC path saved.", Theme.Success);
        }
    }

    string FindMpcExecutable()
    {
        if (!string.IsNullOrEmpty(customMpcPath) && File.Exists(customMpcPath)) return customMpcPath;
        return MpcPlayer.Find();
    }

    void RefreshMpcStatus()
    {
        string exe = FindMpcExecutable();
        if (exe != null)
        {
            mpcPathLabel.Text = "MPC-HC: Ready (" + Path.GetFileName(exe) + ")";
            mpcPathLabel.ForeColor = Theme.Success;
        }
        else
        {
            mpcPathLabel.Text = "MPC-HC: Not detected";
            mpcPathLabel.ForeColor = Theme.Warning;
        }
    }

    void SetStatus(string text, Color dotColor)
    {
        baseStatus = text;
        baseStatusColor = dotColor;
        statusLabel.Text = text;
        statusLabel.ForeColor = dotColor == Theme.TextMuted ? Theme.TextMuted : Theme.TextSecondary;
        footerDot.Tag = dotColor;
        footerDot.Invalidate();
    }

    void ShowToast(string text, Color accent)
    {
        if (miniMode) return;
        toast.Bounds = new Rectangle(18, 68, Math.Max(120, ClientSize.Width - 36), 34);
        toast.ShowMessage(text, accent);
        toast.BringToFront();
        toastTimer.Stop();
        toastTimer.Start();
    }

    void ShowTrayTip(string text)
    {
        trayIcon.ShowBalloonTip(2000, "MPC-HC Watch Party", text, ToolTipIcon.Info);
    }

    void RestoreFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    void RequestLeave()
    {
        if (party == null) return;
        if (confirmLeave)
        {
            var r = MessageBox.Show(this, "Leave this watch party?", "MPC-HC Watch Party",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
        }
        LeaveParty("You left the party.", Theme.TextSecondary);
    }

    void UpdateStatusPill()
    {
        if (party == null)
        {
            statusPill.SetState("Offline", Theme.TextMuted, Theme.BgElevated, Theme.TextSecondary, false);
            tlsLabel.Text = "";
            miniStatusLabel.Text = "OFFLINE";
            miniStatusLabel.ForeColor = Theme.TextMuted;
        }
        else if (hasError)
        {
            statusPill.SetState("Reconnecting", Theme.Warning, Theme.WarningSoft, Theme.Warning, false);
            tlsLabel.Text = "";
            miniStatusLabel.Text = "RECONNECTING";
            miniStatusLabel.ForeColor = Theme.Warning;
        }
        else if (!party.Connected)
        {
            statusPill.SetState("Connecting", Theme.Accent, Theme.AccentSoft, Theme.IsDark ? Theme.AccentHover : Theme.AccentPressed, false);
            tlsLabel.Text = "";
            miniStatusLabel.Text = "CONNECTING";
            miniStatusLabel.ForeColor = Theme.Accent;
        }
        else
        {
            string label = party.RttMs >= 1 ? "Live · " + Math.Round(party.RttMs) + " ms" : "Live";
            statusPill.SetState(label, Theme.Success, Theme.SuccessSoft, Theme.Success, true);
            tlsLabel.Text = isEncrypted ? "TLS ENCRYPTED" : "UNENCRYPTED";
            tlsLabel.ForeColor = isEncrypted ? Theme.Success : Theme.Warning;
            miniStatusLabel.Text = label.ToUpperInvariant();
            miniStatusLabel.ForeColor = Theme.Success;
        }
        if (!miniMode)
        {
            statusPill.Location = new Point(cmdBtn.Left - statusPill.Width - 8, 20);
            int tlsW = string.IsNullOrEmpty(tlsLabel.Text) ? 0 : 94;
            tlsLabel.Bounds = new Rectangle(ClientSize.Width - 18 - tlsW, ClientSize.Height - 30, tlsW, 26);
            statusLabel.Width = Math.Max(60, ClientSize.Width - 36 - tlsW - 18);
        }
    }

    void RefreshDiagnostics()
    {
        if (party == null) return;
        sparkline.SetSamples(party.RttHistory);
        string tls = isEncrypted ? "TLS On" : "Plain TCP";
        string speed = party.Slowed ? "0.95x Catch-up" : "1.00x";
        string mpc = player.Running ? "MPC-HC OK" : "No MPC-HC";
        diagStatsLabel.Text = tls + "  ·  Speed: " + speed + "  ·  Drift: " + Math.Round(party.LastDriftMs) + " ms  ·  " + mpc;
    }

    void RefreshLivePlayback()
    {
        if (party == null) return;
        UpdateStatusPill();
        if (activityTab.Visible) RefreshDiagnostics();

        bool hasFile = player.Running && player.HasFile;
        seekBar.Interactive = miniSeekBar.Interactive = hasFile;
        back10Btn.Enabled = fwd10Btn.Enabled = playPauseBtn.Enabled = hasFile;
        miniBackBtn.Enabled = miniFwdBtn.Enabled = miniPlayBtn.Enabled = hasFile;
        openVideoBtn.Enabled = focusMpcBtn.Enabled = player.Running;

        if (!hasFile)
        {
            playStateLabel.Text = player.Running ? "WAITING FOR VIDEO" : "STARTING MPC-HC…";
            playStateLabel.ForeColor = Theme.TextMuted;
            videoTitleLabel.Text = "Open a video in MPC-HC or drop a file here";
            timeLabel.Text = miniTimeLabel.Text = "--:-- / --:--";
            seekBar.Duration = miniSeekBar.Duration = 0;
            seekBar.Position = miniSeekBar.Position = 0;
            driftMeter.UpdateDrift(0, false);
            playPauseBtn.Text = "Play"; playPauseBtn.IconKind = ButtonIcon.Play;
            miniPlayBtn.IconKind = ButtonIcon.Play;
            return;
        }

        double pos = party.Synced ? party.Position : player.GetPosition();
        if (player.Duration > 0 && pos > player.Duration) pos = player.Duration;
        if (pos < 0) pos = 0;

        videoTitleLabel.Text = string.IsNullOrEmpty(player.CurrentTitle) ? "Playing local video" : player.CurrentTitle;
        seekBar.Duration = miniSeekBar.Duration = player.Duration;
        seekBar.Position = miniSeekBar.Position = pos;
        timeLabel.Text = miniTimeLabel.Text = Party.FormatTime(pos) + " / " + Party.FormatTime(player.Duration);
        driftMeter.UpdateDrift(party.LastDriftMs, party.Synced && !player.Paused);

        if (player.Paused)
        {
            playStateLabel.Text = "PAUSED";
            playStateLabel.ForeColor = Theme.Warning;
            playPauseBtn.Text = "Play"; playPauseBtn.IconKind = ButtonIcon.Play;
            miniPlayBtn.IconKind = ButtonIcon.Play;
        }
        else if (party.Slowed)
        {
            playStateLabel.Text = "CATCHING SYNC · 0.95×";
            playStateLabel.ForeColor = Theme.Accent;
            playPauseBtn.Text = "Pause"; playPauseBtn.IconKind = ButtonIcon.Pause;
            miniPlayBtn.IconKind = ButtonIcon.Pause;
        }
        else
        {
            playStateLabel.Text = "PLAYING IN SYNC";
            playStateLabel.ForeColor = Theme.Success;
            playPauseBtn.Text = "Pause"; playPauseBtn.IconKind = ButtonIcon.Pause;
            miniPlayBtn.IconKind = ButtonIcon.Pause;
        }
    }

    static string NewCode()
    {
        const string letters = "abcdefghjkmnpqrstuvwxyz23456789";
        var random = new byte[12];
        using (var generator = RandomNumberGenerator.Create()) generator.GetBytes(random);
        var text = new StringBuilder();
        foreach (byte b in random) text.Append(letters[b % letters.Length]);
        return text.ToString();
    }

    async void Join()
    {
        string host = serverBox.Text.Trim(), user = nameBox.Text.Trim(), room = codeBox.Text.Trim();
        int port = 8999, colon = host.LastIndexOf(':');
        if (colon >= 0 && int.TryParse(host.Substring(colon + 1), out port)) host = host.Substring(0, colon);
        if (user == "" || room == "" || host == "" || port < 1 || port > 65535)
        {
            ShowToast("Enter your name, party code, and server.", Theme.Warning);
            return;
        }
        recentRooms.RemoveAll(delegate(string r) { return string.Equals(r, room, StringComparison.OrdinalIgnoreCase); });
        recentRooms.Insert(0, room);
        if (recentRooms.Count > 6) recentRooms.RemoveAt(recentRooms.Count - 1);
        SaveSettings();

        if (!StartPlayer()) return;

        var mine = party = new Party(player, user, room, Send, () => clock.Elapsed.TotalSeconds);
        mine.Changed += ShowMembers;
        mine.StateUpdated += delegate { if (party == mine) RefreshLivePlayback(); };
        mine.ChatReceived += delegate(string sender, string text)
        {
            if (party != mine) return;
            chatFeed.Add(new ChatMessage { Sender = sender, Text = text, Time = DateTime.Now.ToString("HH:mm"), IsSelf = sender == mine.Name });
            if (!chatTab.Visible)
            {
                unreadChat++;
                tabs.SetBadge(1, true);
                ShowToast(sender + ": " + text, Theme.Accent);
            }
        };
        mine.Activity += delegate(string kind, string text)
        {
            if (party != mine) return;
            activityLog.Add(kind, text);
            if (kind == "join" || kind == "leave")
                chatFeed.Add(new ChatMessage { Text = text, IsSystem = true });
        };

        hasError = false;
        isEncrypted = false;
        SetJoined(true);
        while (party == mine)
        {
            string problem;
            try
            {
                hasError = false;
                SetStatus("Connecting to " + host + ":" + port + "…", Theme.Accent);
                UpdateStatusPill();
                await Talk(mine, host, port);
                problem = "Connection lost.";
            }
            catch (PartyException error)
            {
                if (party == mine) LeaveParty(error.Message, Theme.Danger);
                return;
            }
            catch (Exception error) { problem = error.GetBaseException().Message; }
            if (party != mine) return;
            Disconnect();
            hasError = true;
            activityLog.Add("warn", problem + " Reconnecting…");
            SetStatus(problem + " Trying again…", Theme.Warning);
            UpdateStatusPill();
            await Task.Delay(3000);
        }
    }

    async Task Talk(Party mine, string host, int port)
    {
        var client = connection = new TcpClient { NoDelay = true, SendTimeout = 5000 };
        lastHeard = clock.Elapsed.TotalSeconds;
        await client.ConnectAsync(host, port);
        stream = client.GetStream();
        var reader = new StreamReader(stream);
        Send(new { TLS = new { startTLS = "send" } });
        string line = await reader.ReadLineAsync();
        bool encrypted = line != null && line.Contains("\"true\"");
        isEncrypted = encrypted;
        if (encrypted)
        {
            var secure = new SslStream(stream);
            await secure.AuthenticateAsClientAsync(host);
            stream = secure;
            reader = new StreamReader(stream);
        }
        if (party != mine) return;
        mine.SendHello();
        while ((line = await reader.ReadLineAsync()) != null && party == mine)
        {
            if (line == "") continue;
            lastHeard = clock.Elapsed.TotalSeconds;
            var message = json.DeserializeObject(line) as Dictionary<string, object>;
            if (message == null) throw new PartyException("That server does not speak the Syncplay protocol.");
            mine.Receive(message);
            if (message.ContainsKey("Hello"))
            {
                hasError = false;
                SetStatus(encrypted ? "Connected · Room " + mine.Room : "Connected (unencrypted) · Room " + mine.Room,
                    encrypted ? Theme.Success : Theme.Warning);
                ShowToast("Joined room " + mine.Room, Theme.Success);
                UpdateStatusPill();
            }
        }
    }

    void Send(object message)
    {
        if (stream == null) return;
        var bytes = Encoding.UTF8.GetBytes(json.Serialize(message) + "\r\n");
        try { stream.Write(bytes, 0, bytes.Length); }
        catch (IOException) { if (connection != null) connection.Close(); }
        catch (ObjectDisposedException) { }
    }

    void CheckAlive()
    {
        if (party == null) return;
        if (joinedPlayer && !player.Running) LeaveParty("MPC-HC was closed.", Theme.Warning);
        else if (connection != null && clock.Elapsed.TotalSeconds - lastHeard > 10) connection.Close();
        joinedPlayer = player.Running;
    }

    bool StartPlayer()
    {
        if (player.Running) return true;
        string exe = FindMpcExecutable();
        if (exe == null)
            using (var dialog = new OpenFileDialog { Title = "Where is MPC-HC?", Filter = "MPC-HC|mpc-hc*.exe|Executables|*.exe" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return false;
                exe = customMpcPath = dialog.FileName;
                SaveSettings();
                RefreshMpcStatus();
            }
        try { player.Start(exe); }
        catch (System.ComponentModel.Win32Exception error)
        {
            ShowToast("Could not start MPC-HC: " + error.Message, Theme.Danger);
            return false;
        }
        return true;
    }

    void Disconnect()
    {
        stream = null;
        if (connection != null) connection.Close();
        connection = null;
        if (party != null) party.Disconnected();
    }

    void LeaveParty(string reason, Color color)
    {
        Disconnect();
        party = null;
        joinedPlayer = false;
        hasError = false;
        isEncrypted = false;
        unreadChat = 0;
        tabs.SetBadge(1, false);
        if (miniMode) SetMiniMode(false);
        SetJoined(false);
        if (!string.IsNullOrEmpty(reason)) SetStatus(reason, color);
        UpdateStatusPill();
    }

    void SetJoined(bool joined)
    {
        uiJoined = joined;
        if (!miniMode)
        {
            idlePanel.Visible = !joined && !settingsOpen;
            activePanel.Visible = joined && !settingsOpen;
            MinimumSize = new Size(420, joined ? 580 : 468);
            if (joined && ClientSize.Height < 610) ClientSize = new Size(Math.Max(ClientSize.Width, 456), 618);
            else if (!joined) ClientSize = new Size(Math.Max(ClientSize.Width, 456), 468);
        }
        readyBtn.Variant = ButtonVariant.Secondary;
        readyBtn.Text = "Ready";
        if (!joined)
        {
            membersList.SetEntries(new List<MemberEntry>());
            membersBadge.Text = "0";
            chatFeed.Clear();
            activityLog.Clear();
        }
        else
        {
            tabs.SelectedIndex = 0;
            partyTab.Visible = true; chatTab.Visible = activityTab.Visible = libraryTab.Visible = false;
            RefreshLivePlayback();
        }
        LayoutControls();
    }

    void ShowMembers()
    {
        if (party == null) return;
        var list = new List<MemberEntry>();
        int readyCount = 0, total = 0;
        foreach (var m in party.Members)
        {
            total++;
            bool? r = null;
            if (party.MemberReady.ContainsKey(m.Key)) r = party.MemberReady[m.Key];
            if (r == true) readyCount++;
            bool mismatch = m.Value != null && player.HasFile && Math.Abs(m.Value.Value - player.Duration) > 2.5;
            list.Add(new MemberEntry
            {
                Name = m.Key,
                IsSelf = m.Key == party.Name,
                Duration = m.Value,
                SelfDuration = player.HasFile ? (double?)player.Duration : null,
                LengthMismatch = mismatch,
                Ready = r
            });
        }
        membersBadge.Text = readyCount > 0 ? readyCount + "/" + total : total.ToString();
        membersList.SetEntries(list);
    }

    static string SettingsPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "mpc-hc-watch-party", "settings.txt");
    }

    void LoadSettings()
    {
        try
        {
            string path = SettingsPath();
            if (!File.Exists(path)) return;
            foreach (string line in File.ReadAllLines(path))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim();
                string v = line.Substring(eq + 1).Trim();
                if (k == "name" && v.Length > 0) nameBox.Text = v.Length > 16 ? v.Substring(0, 16) : v;
                else if (k == "server" && v.Length > 0) serverBox.Text = v;
                else if (k == "theme" && v.Length > 0) currentThemeId = v;
                else if (k == "topmost") TopMost = (v == "1");
                else if (k == "osd") showOsd = player.ShowOsd = (v != "0");
                else if (k == "tray") minimizeToTray = (v == "1");
                else if (k == "confirmLeave") confirmLeave = (v != "0");
                else if (k == "mpcPath") customMpcPath = v;
                else if (k == "room" && v.Length > 0) recentRooms.Add(v);
                else if (k == "recentFile" && v.Length > 0 && File.Exists(v)) recentFiles.Add(v);
            }
            idleServerLabel.Text = ShortServer() + " ▾";
        }
        catch { }
    }

    void SaveSettings()
    {
        try
        {
            string path = SettingsPath();
            string dir = Path.GetDirectoryName(path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var lines = new List<string> {
                "name=" + nameBox.Text.Trim(),
                "server=" + serverBox.Text.Trim(),
                "theme=" + currentThemeId,
                "topmost=" + (topMostToggle.Checked ? "1" : "0"),
                "osd=" + (showOsd ? "1" : "0"),
                "tray=" + (minimizeToTray ? "1" : "0"),
                "confirmLeave=" + (confirmLeave ? "1" : "0"),
                "mpcPath=" + (customMpcPath ?? "")
            };
            for (int i = 0; i < recentRooms.Count; i++) lines.Add("room=" + recentRooms[i]);
            for (int i = 0; i < recentFiles.Count; i++) lines.Add("recentFile=" + recentFiles[i]);
            string tmp = path + ".tmp";
            File.WriteAllLines(tmp, lines.ToArray());
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }
        catch { }
    }

    [STAThread]
    static void Main()
    {
        Theme.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
