using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public interface IPlayer
{
    bool HasFile { get; }
    bool Paused { get; }
    double Duration { get; }
    double GetPosition();
    void SetPaused(bool paused);
    void Seek(double seconds);
    void SetSpeed(double rate);
    void ShowMessage(string text);
}

public class PartyException : Exception
{
    public PartyException(string message) : base(message) { }
}

/// Keeps one player in step with a party. Speaks the Syncplay protocol (JSON messages); has no I/O of its own.
public class Party
{
    const double SeekDrift = 2;        // further off than this: jump
    const double SlowDrift = 0.15;     // further ahead than this: play slower until caught up
    const double CaughtUp = 0.04;
    const double SlowRate = 0.95;
    const double UserSeek = 1;         // the player moved further than this from the party: a person did it
    const double NextEpisode = 0.8;    // party is past this share of the old file: a newly opened file starts over

    readonly IPlayer player;
    readonly string room;
    readonly Action<object> send;
    readonly Func<double> clock;

    /// Everyone in the party, with the length of the file they have open (null: none).
    public readonly SortedDictionary<string, double?> Members = new SortedDictionary<string, double?>();
    public string Name { get; private set; }
    public event Action Changed = delegate { };

    bool connected, waitingForList, adoptNext, synced, slowed, ended;
    bool fileJustOpened, switchedFile, unsentChange, unsentSeek;
    double lastDuration;
    double partyPosition, partyUpdated;
    bool partyPaused = true;
    int clientIgnoring, serverIgnoring;
    double rtt, averageRtt;

    public Party(IPlayer player, string name, string room, Action<object> send, Func<double> clock)
    {
        this.player = player;
        this.room = room;
        this.send = send;
        this.clock = clock;
        Name = name;
    }

    double PartyNow { get { return partyPosition + (partyPaused ? 0 : clock() - partyUpdated); } }

    public void SendHello()
    {
        send(Msg("Hello", new Dictionary<string, object> {
            { "username", Name },
            { "room", Msg("name", room) },
            { "version", "1.2.255" },     // what Syncplay clients send for old servers
            { "realversion", "1.7.6" },   // the protocol level spoken here
            { "features", new Dictionary<string, object> {
                { "featureList", true }, { "sharedPlaylists", false }, { "chat", false }, { "readiness", false },
                { "managedRooms", false }, { "persistentRooms", false }, { "uiMode", "GUI" } } } }));
    }

    public void Receive(Dictionary<string, object> message)
    {
        foreach (var part in message)
        {
            var body = part.Value as Dictionary<string, object>;
            if (body == null) continue;
            if (part.Key == "Hello")
            {
                connected = true;
                Name = (string)Get(body, "username") ?? Name;
                AnnounceFile();
            }
            else if (part.Key == "List") ReceiveList(body);
            else if (part.Key == "Set") ReceiveUsers(Get(body, "user") as Dictionary<string, object>);
            else if (part.Key == "State") ReceiveState(body);
            else if (part.Key == "Error") throw new PartyException("Server: " + Get(body, "message"));
        }
    }

    public void Disconnected()
    {
        connected = synced = adoptNext = unsentChange = unsentSeek = false;
        clientIgnoring = serverIgnoring = 0;
        rtt = averageRtt = 0;
        Members.Clear();
        NormalSpeed();
        Changed();
    }

    // ---- what happens in the player ----

    public void FileOpened()
    {
        fileJustOpened = true;
        switchedFile = lastDuration > 0;
        ended = synced = false;
        AnnounceFile();
    }

    public void FileClosed()
    {
        synced = adoptNext = ended = slowed = false;
        if (connected) send(Msg("Set", Msg("file", null)));
        if (connected) Members[Name] = null;
        Changed();
    }

    public void PlayStateChanged()
    {
        if (!player.Paused) ended = false;
        if (!synced || ended || player.Paused == partyPaused) return;
        if (player.Paused && NearEnd(player.GetPosition())) return;
        partyPaused = player.Paused;
        SendChange(false);
    }

    public void Seeked(double position)
    {
        if (!synced || ended || Math.Abs(position - PartyNow) <= UserSeek) return;
        SendChange(true);
    }

    public void ReachedEnd()
    {
        ended = true;
    }

    // ---- what happens in the party ----

    void AnnounceFile()
    {
        if (!connected) return;
        if (player.HasFile)
            // Syncplay's own marker for a private file name; size 0 means "not shared".
            send(Msg("Set", Msg("file", new Dictionary<string, object> {
                { "name", "**Hidden filename**" }, { "duration", player.Duration }, { "size", 0 } })));
        waitingForList = true;
        send(Msg("List", null));
    }

    void ReceiveList(Dictionary<string, object> rooms)
    {
        Members.Clear();
        var users = Get(rooms, room) as Dictionary<string, object>;
        if (users != null)
            foreach (var user in users) Members[user.Key] = FileLength(user.Value as Dictionary<string, object>);
        if (waitingForList && player.HasFile) StartSync();
        waitingForList = false;
        Changed();
    }

    void ReceiveUsers(Dictionary<string, object> users)
    {
        if (users == null) return;
        foreach (var user in users)
        {
            var info = user.Value as Dictionary<string, object>;
            if (info == null) continue;
            var userRoom = Get(info, "room") as Dictionary<string, object>;
            var what = Get(info, "event") as Dictionary<string, object>;
            if ((what != null && what.ContainsKey("left")) || (userRoom != null && !room.Equals(Get(userRoom, "name"))))
                Members.Remove(user.Key);
            else if (info.ContainsKey("file") || !Members.ContainsKey(user.Key))
                Members[user.Key] = FileLength(info);
        }
        Changed();
    }

    /// Decides who leads: a newcomer follows the party, but the first file (or the next episode) sets the position.
    void StartSync()
    {
        bool othersWatching = Members.Any(m => m.Key != Name && m.Value != null);
        bool nextEpisode = fileJustOpened && switchedFile && PartyNow > lastDuration * NextEpisode;
        bool pause = fileJustOpened;
        fileJustOpened = false;
        lastDuration = player.Duration;
        if (othersWatching && !nextEpisode)
        {
            adoptNext = true;
            return;
        }
        partyPaused = pause || player.Paused;
        synced = true;
        if (player.Paused != partyPaused) player.SetPaused(partyPaused);
        SendChange(true);
    }

    void ReceiveState(Dictionary<string, object> state)
    {
        object echo = null;
        var ping = Get(state, "ping") as Dictionary<string, object>;
        if (ping != null)
        {
            echo = Get(ping, "latencyCalculation");
            double sent = Number(Get(ping, "clientLatencyCalculation"));
            if (sent > 0)
            {
                rtt = Math.Max(0, clock() - sent);
                averageRtt = averageRtt == 0 ? rtt : averageRtt * 0.85 + rtt * 0.15;
            }
        }

        // Both sides number their changes, so a state sent before the other side saw a change is not applied over it.
        var ignoring = Get(state, "ignoringOnTheFly") as Dictionary<string, object>;
        if (ignoring != null)
        {
            if (ignoring.ContainsKey("server"))
            {
                serverIgnoring = (int)Number(ignoring["server"]);
                clientIgnoring = 0;
            }
            else if (ignoring.ContainsKey("client") && (int)Number(ignoring["client"]) == clientIgnoring) clientIgnoring = 0;
        }

        if (clientIgnoring == 0 && unsentChange)
        {
            SendChange(unsentSeek, echo);
            return;
        }
        var play = Get(state, "playstate") as Dictionary<string, object>;
        if (clientIgnoring == 0 && play != null && Get(play, "paused") is bool)
            Follow(Number(Get(play, "position")), (bool)play["paused"], true.Equals(Get(play, "doSeek")), Get(play, "setBy") as string);
        SendState(false, echo);
    }

    void Follow(double position, bool paused, bool seek, string by)
    {
        if (!paused) position += averageRtt / 2;
        partyPosition = position;
        partyPaused = paused;
        partyUpdated = clock();
        if (adoptNext)
        {
            adoptNext = false;
            synced = seek = true;
        }
        if (!synced) return;
        if (NearEnd(position) && (ended || NearEnd(player.GetPosition()))) return;
        ended = false;

        double ahead = player.GetPosition() - position;
        if (clientIgnoring != 0) return;   // the user acted while the player was answering
        bool mine = by == Name;
        bool toggle = player.Paused != paused;
        bool jump = (seek && !mine) || Math.Abs(ahead) > SeekDrift || (toggle && Math.Abs(ahead) > SlowDrift);
        if (jump) player.Seek(position);
        if (toggle) player.SetPaused(paused);
        if (jump || paused) NormalSpeed();
        else if (!slowed && !mine && ahead > SlowDrift)
        {
            slowed = true;
            player.SetSpeed(SlowRate);
        }
        else if (slowed && ahead < CaughtUp) NormalSpeed();

        if (by == null || mine) return;
        if (seek) player.ShowMessage(by + " is at " + FormatTime(position));
        else if (toggle) player.ShowMessage(by + (paused ? " paused" : " resumed"));
    }

    void SendChange(bool seek, object echo = null)
    {
        partyPosition = player.GetPosition();
        partyUpdated = clock();
        if (clientIgnoring != 0)
        {
            // The server drops a change that overtakes its last answer: wait for that answer, then send where we ended up.
            unsentChange = true;
            unsentSeek |= seek;
            return;
        }
        unsentChange = unsentSeek = false;
        clientIgnoring++;
        SendState(seek, echo, true);
    }

    void SendState(bool seek, object echo, bool change = false)
    {
        var state = new Dictionary<string, object>();
        // Without a file we repeat the party's own position: the server remembers our last one, and would pull
        // everyone back to it when we open a file again.
        if (change || clientIgnoring == 0)
            state["playstate"] = new Dictionary<string, object> {
                { "position", synced && !ended ? player.GetPosition() : PartyNow }, { "paused", partyPaused }, { "doSeek", seek } };
        var ping = new Dictionary<string, object> { { "clientLatencyCalculation", clock() }, { "clientRtt", rtt } };
        if (echo != null) ping["latencyCalculation"] = echo;
        state["ping"] = ping;
        var ignoring = new Dictionary<string, object>();
        if (serverIgnoring != 0) ignoring["server"] = serverIgnoring;
        if (clientIgnoring != 0) ignoring["client"] = clientIgnoring;
        if (ignoring.Count > 0) state["ignoringOnTheFly"] = ignoring;
        serverIgnoring = 0;
        send(Msg("State", state));
    }

    void NormalSpeed()
    {
        if (!slowed) return;
        slowed = false;
        player.SetSpeed(1);
    }

    bool NearEnd(double position) { return player.Duration > 0 && position > player.Duration - 1; }

    public static string FormatTime(double seconds)
    {
        return TimeSpan.FromSeconds(Math.Min(seconds, 359999)).ToString(seconds >= 3600 ? @"h\:mm\:ss" : @"m\:ss");
    }

    static double? FileLength(Dictionary<string, object> user)
    {
        var file = user == null ? null : Get(user, "file") as Dictionary<string, object>;
        return file == null || file.Count == 0 ? (double?)null : Number(Get(file, "duration"));
    }

    static object Get(Dictionary<string, object> from, string key)
    {
        object value;
        return from.TryGetValue(key, out value) ? value : null;
    }

    static double Number(object value)
    {
        double number = value is IConvertible && !(value is string) ? Convert.ToDouble(value, CultureInfo.InvariantCulture) : 0;
        return double.IsNaN(number) || double.IsInfinity(number) || number < 0 ? 0 : number;
    }

    static Dictionary<string, object> Msg(string key, object value)
    {
        return new Dictionary<string, object> { { key, value } };
    }
}
