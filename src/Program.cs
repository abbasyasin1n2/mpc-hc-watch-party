using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: AssemblyTitle("MPC-HC Watch Party")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]   // without it .NET falls back to outdated TLS versions

public class MainForm : Form
{
    readonly TextBox name = new TextBox { Text = "Guest", MaxLength = 16 };
    readonly TextBox code = new TextBox { Text = NewCode(), MaxLength = 35 };
    readonly TextBox server = new TextBox { Text = "syncplay.pl:8999" };
    readonly Button copy = new Button { Text = "C&opy", AutoSize = true };
    readonly Button join = new Button { Text = "&Join party", AutoSize = true, Dock = DockStyle.Fill };
    readonly Label status = new Label { Text = "Share the code, or paste a friend's code over it.", AutoSize = true };
    readonly ListBox members = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, AccessibleName = "People in the party" };
    readonly Timer watchdog = new Timer { Interval = 1000, Enabled = true };

    readonly MpcPlayer player = new MpcPlayer();
    readonly JavaScriptSerializer json = new JavaScriptSerializer();
    readonly Stopwatch clock = Stopwatch.StartNew();
    Party party;
    TcpClient connection;
    Stream stream;
    double lastHeard;

    public MainForm()
    {
        Text = "MPC-HC Watch Party";
        Font = SystemFonts.MessageBoxFont;
        ClientSize = new Size(400, 330);
        MinimumSize = Size;
        AcceptButton = join;

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Padding = new Padding(8) };
        grid.ColumnStyles.Add(new ColumnStyle());
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.ColumnStyles.Add(new ColumnStyle());
        AddRow(grid, 0, "Your &name", name);
        AddRow(grid, 1, "Party &code", code);
        grid.Controls.Add(copy, 2, 1);
        AddRow(grid, 2, "&Server", server);
        foreach (var wide in new Control[] { join, status, members })
        {
            grid.Controls.Add(wide);
            grid.SetColumnSpan(wide, 3);
        }
        for (int row = 0; row < 5; row++) grid.RowStyles.Add(new RowStyle());
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(grid);

        copy.Click += delegate { if (code.Text.Trim() != "") Clipboard.SetText(code.Text.Trim()); };
        join.Click += delegate { if (party == null) Join(); else LeaveParty("You left the party."); };
        FormClosing += delegate { if (party != null) LeaveParty(""); };
        watchdog.Tick += delegate { CheckAlive(); };

        player.FileOpened += delegate { if (party != null) party.FileOpened(); };
        player.FileClosed += delegate { if (party != null) party.FileClosed(); };
        player.PlayStateChanged += delegate { if (party != null) party.PlayStateChanged(); };
        player.Seeked += position => { if (party != null) party.Seeked(position); };
        player.ReachedEnd += delegate { if (party != null) party.ReachedEnd(); };
        player.Closed += delegate { if (party != null) LeaveParty("MPC-HC was closed."); };
    }

    static void AddRow(TableLayoutPanel grid, int row, string label, Control field)
    {
        grid.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        field.Dock = DockStyle.Fill;
        grid.Controls.Add(field, 1, row);
    }

    static string NewCode()
    {
        const string letters = "abcdefghjkmnpqrstuvwxyz23456789";   // no look-alikes
        var random = new byte[12];
        using (var generator = RandomNumberGenerator.Create()) generator.GetBytes(random);
        var text = new StringBuilder();
        foreach (byte b in random) text.Append(letters[b % letters.Length]);
        return text.ToString();
    }

    async void Join()
    {
        string host = server.Text.Trim(), user = name.Text.Trim(), room = code.Text.Trim();
        int port = 8999, colon = host.LastIndexOf(':');
        if (colon >= 0 && int.TryParse(host.Substring(colon + 1), out port)) host = host.Substring(0, colon);
        if (user == "" || room == "" || host == "" || port < 1 || port > 65535)
        {
            status.Text = "Fill in your name, a party code and a server.";
            return;
        }
        if (!StartPlayer()) return;

        var mine = party = new Party(player, user, room, Send, () => clock.Elapsed.TotalSeconds);
        mine.Changed += ShowMembers;
        SetJoined(true);
        while (party == mine)
        {
            string problem;
            try
            {
                status.Text = "Connecting...";
                await Talk(mine, host, port);
                problem = "Connection lost.";
            }
            catch (PartyException error)
            {
                if (party == mine) LeaveParty(error.Message);
                return;
            }
            catch (Exception error) { problem = error.GetBaseException().Message; }
            if (party != mine) return;
            Disconnect();
            status.Text = problem + " Trying again...";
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
                status.Text = "In the party" + (encrypted ? "" : " (connection not encrypted)") + ". Open your video in MPC-HC.";
        }
    }

    void Send(object message)
    {
        if (stream == null) return;
        var bytes = Encoding.UTF8.GetBytes(json.Serialize(message) + "\r\n");
        try { stream.Write(bytes, 0, bytes.Length); }
        catch (IOException) { connection.Close(); }          // the read loop notices and reconnects
        catch (ObjectDisposedException) { }
    }

    void CheckAlive()
    {
        if (party == null) return;
        if (joinedPlayer && !player.Running) LeaveParty("MPC-HC was closed.");
        // The server speaks every second, so silence means a dead connection.
        else if (connection != null && clock.Elapsed.TotalSeconds - lastHeard > 10) connection.Close();
        joinedPlayer = player.Running;
    }
    bool joinedPlayer;

    bool StartPlayer()
    {
        if (player.Running) return true;
        string exe = MpcPlayer.Find();
        if (exe == null)
            using (var dialog = new OpenFileDialog { Title = "Where is MPC-HC?", Filter = "MPC-HC|mpc-hc*.exe" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return false;
                exe = dialog.FileName;
            }
        try { player.Start(exe); }
        catch (System.ComponentModel.Win32Exception error)
        {
            status.Text = "Could not start MPC-HC: " + error.Message;
            return false;
        }
        return true;
    }

    void Disconnect()
    {
        stream = null;
        if (connection != null) connection.Close();
        connection = null;
        party.Disconnected();
    }

    void LeaveParty(string reason)
    {
        Disconnect();
        party = null;
        joinedPlayer = false;
        SetJoined(false);
        status.Text = reason;
    }

    void SetJoined(bool joined)
    {
        name.Enabled = code.Enabled = server.Enabled = !joined;
        join.Text = joined ? "&Leave party" : "&Join party";
    }

    void ShowMembers()
    {
        members.BeginUpdate();
        members.Items.Clear();
        foreach (var member in party.Members)
        {
            string file = member.Value == null ? "no video open" : Party.FormatTime(member.Value.Value);
            if (member.Value != null && player.HasFile && Math.Abs(member.Value.Value - player.Duration) > 2.5)
                file += ", different length from yours";
            members.Items.Add(member.Key + (member.Key == party.Name ? " (you)" : "") + " - " + file);
        }
        members.EndUpdate();
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new MainForm());
    }
}
