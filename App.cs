using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;

public class Settings
{
    public Rectangle Area;
    public int Colour;
    public int Tolerance, Action;
    public int Delay = 500;
    public bool Repeat;
    public bool Smooth = true;
    public bool SmartTeleport;
    public int Travel = 300;
    public bool MouseEvents = true;
    public int Hover = 200;
    public Keys Shortcut = Keys.F8;
}

sealed class App : Form
{
    static readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AutoColourClicker");
    static readonly string file = Path.Combine(folder,"settings.xml");
    static readonly Color ink = Color.FromArgb(27,36,55), muted = Color.FromArgb(85,99,121),
        blue = Color.FromArgb(48,78,201), pale = Color.FromArgb(232,238,255);
    readonly Timer timer = new Timer { Interval = 50 };
    readonly Stopwatch clock = new Stopwatch();
    Settings s = new Settings();
    Scanner scanner;
    Trigger trigger;
    Panel options, swatch;
    Label status, colour, area, feedback;
    Button toggle, key;
    NumericUpDown tolerance, delay, travel, hover;
    Point origin, destination;
    long started, arrivedAt;
    bool moving;
    ComboBox action;
    CheckBox repeat, smooth, events, smart;
    int nudgePhase;
    bool recording, registered, selecting;
    int count;

    [STAThread]
    static void Main()
    {
        Desktop.EnableScaling();
        Application.EnableVisualStyles();
        Application.Run(new App());
    }

    static Font Face(int size, bool bold)
    {
        return new Font("Segoe UI",size,bold ? FontStyle.Bold : FontStyle.Regular,GraphicsUnit.Pixel);
    }

    static T Place<T>(Control parent, T c, int x,int y,int w,int h) where T:Control
    {
        c.SetBounds(x,y,w,h);
        parent.Controls.Add(c);
        return c;
    }

    static Label Caption(Control parent,string text,int x,int y,int w,int size,bool bold)
    {
        return Place(parent,new Label {Text=text,Font=Face(size,bold),ForeColor=bold ? ink : muted,
            TextAlign=ContentAlignment.MiddleLeft},x,y,w,32);
    }

    static Button Press(Control parent,string text,int x,int y,int w,EventHandler handler)
    {
        var b = Place(parent,new Button {Text=text,FlatStyle=FlatStyle.Flat,BackColor=pale,
            ForeColor=blue,Font=Face(14,true),Cursor=Cursors.Hand},x,y,w,38);
        b.FlatAppearance.BorderSize=0;
        b.Click += handler;
        return b;
    }

    public App()
    {
        try
        {
            if (File.Exists(file))
                using (var stream = File.OpenRead(file))
                    s = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(stream);
        }
        catch { s = new Settings(); }
        Text = "Auto Colour Clicker";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        Font = Face(15,false);
        ClientSize = new Size(480,694);
        BackColor = Color.FromArgb(244,246,251);
        ForeColor = ink;
        Caption(this,Text,24,19,242,24,true);
        Caption(this,"v"+Application.ProductVersion,270,21,80,13,false);
        status = Caption(this,"IDLE",358,20,98,12,true);
        status.TextAlign = ContentAlignment.MiddleCenter;
        status.BackColor = pale;
        options = Place(this,new Panel {BackColor=Color.White},24,72,432,500);
        Caption(options,"Target colour",18,10,200,14,true);
        swatch = Place(options,new Panel(),20,47,32,32);
        colour = Caption(options,"",62,47,185,16,false);
        Press(options,"Pick colour",274,44,138,delegate { SelectTarget(true); });
        Caption(options,"Scan area",18,91,120,14,true);
        Press(options,"Preview",153,86,100,delegate { SelectTarget(false,true); });
        area = Caption(options,"",18,127,250,14,false);
        Press(options,"Select area",274,124,138,delegate { SelectTarget(false); });
        Caption(options,"On match",18,174,170,14,true);
        Caption(options,"RGB tolerance",274,174,144,14,true);
        action = Place(options,new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList},20,209,231,30);
        action.Items.AddRange(new object[]{"Left click","Right click","Double click","Move pointer","Detect only"});
        action.SelectedIndex = s.Action >= 0 && s.Action < 5 ? s.Action : 0;
        tolerance = Place(options,new NumericUpDown {Maximum=255,Value=Math.Max(0,Math.Min(255,s.Tolerance))},276,209,136,30);
        repeat = Place(options,new CheckBox {Text="Repeat while visible",Checked=s.Repeat},20,269,230,30);
        Caption(options,"Cooldown (ms)",274,241,145,14,true);
        delay = Place(options,new NumericUpDown {Minimum=0,Maximum=60000,Increment=1,
            Value=Math.Max(0,Math.Min(60000,s.Delay))},276,273,136,30);
        smooth = Place(options,new CheckBox {Text="Smooth movement",Checked=s.Smooth},20,333,230,30);
        Caption(options,"Travel time (ms)",274,305,150,14,true);
        travel = Place(options,new NumericUpDown {Minimum=100,Maximum=3000,Increment=50,
            Value=Math.Max(100,Math.Min(3000,s.Travel))},276,337,136,30);
        events = Place(options,new CheckBox {Text="Send mouse events",Checked=s.MouseEvents},20,395,230,30);
        smart = Place(options,new CheckBox {Text="Smart teleport",Checked=s.SmartTeleport},20,395,230,30);
        Caption(options,"Hover time (ms)",274,367,152,14,true);
        hover = Place(options,new NumericUpDown {Minimum=0,Maximum=3000,Increment=50,
            Value=Math.Max(0,Math.Min(3000,s.Hover))},276,399,136,30);
        EventHandler updateMovement = delegate {
            smooth.Enabled=action.SelectedIndex!=4;
            travel.Enabled=smooth.Enabled && smooth.Checked;
            events.Visible=smooth.Checked;
            events.Enabled=travel.Enabled;
            smart.Visible=!smooth.Checked;
            smart.Enabled=smooth.Enabled && !smooth.Checked;
            hover.Enabled=action.SelectedIndex<3 && (smooth.Checked || smart.Checked);
        };
        smooth.CheckedChanged += updateMovement;
        smart.CheckedChanged += updateMovement;
        action.SelectedIndexChanged += updateMovement;
        updateMovement(null,EventArgs.Empty);
        Caption(options,"Global toggle key",18,447,222,15,true);
        key = Press(options,"",236,444,176,delegate {
            recording=true;
            key.Text="Press keys…";
            feedback.Text="Press a key or combination. Esc cancels.";
        });
        feedback = Caption(this,"",24,581,440,14,false);
        toggle = Press(this,"",24,620,432,Toggle);
        toggle.Height=50;
        toggle.Font=Face(17,true);
        toggle.ForeColor=Color.White;
        timer.Tick += Tick;
        Shown += delegate { Bind(s.Shortcut); RefreshState(); };
        Deactivate += delegate { if (recording) CancelRecord(); };
        FormClosing += delegate { Stop(); Save(); if (registered) Desktop.UnregisterHotKey(Handle,1); };
    }

    void Save()
    {
        s.Action=action.SelectedIndex;
        s.Repeat=repeat.Checked;
        s.Smooth=smooth.Checked;
        s.SmartTeleport=smart.Checked;
        s.Travel=(int)travel.Value;
        s.MouseEvents=events.Checked;
        s.Hover=(int)hover.Value;
        s.Delay=(int)delay.Value;
        s.Tolerance=(int)tolerance.Value;
        try
        {
            Directory.CreateDirectory(folder);
            using (var stream=File.Create(file)) new XmlSerializer(typeof(Settings)).Serialize(stream,s);
        }
        catch { feedback.Text="Could not save preferences."; }
    }

    string Shortcut { get { return new KeysConverter().ConvertToString(s.Shortcut); } }

    void RefreshState()
    {
        bool running = scanner != null;
        options.Enabled=!running;
        swatch.BackColor=s.Colour==0 ? pale : Color.FromArgb(s.Colour);
        colour.Text=s.Colour==0 ? "Choose a pixel" : "#" + (s.Colour & 0xffffff).ToString("X6");
        Rectangle r=s.Area;
        area.Text=r.Width<=0 ? "Choose a rectangle" :
            string.Format("{0} × {1} px   ({2}, {3})",r.Width,r.Height,r.X,r.Y);
        key.Text=registered ? Shortcut : "Set shortcut";
        toggle.Text=(running ? "Stop" : "Start scanning") + (registered ? "   ·   "+Shortcut : "");
        toggle.BackColor=running ? Color.FromArgb(182,45,65) : blue;
        status.Text=running ? "SCANNING" : "IDLE";
        status.ForeColor=running ? Color.DarkGreen : muted;
        status.BackColor=running ? Color.Honeydew : pale;
        feedback.Text=!registered ? "Shortcut unavailable. Choose another key." :
            running ? "Watching the selected area…" : "Stopped. Settings are saved on start or exit.";
    }

    bool Bind(Keys value)
    {
        uint mods=0x4000;
        if ((value & Keys.Control)!=0) mods|=2;
        if ((value & Keys.Shift)!=0) mods|=4;
        if ((value & Keys.Alt)!=0) mods|=1;
        if (registered) Desktop.UnregisterHotKey(Handle,1);
        registered=Desktop.RegisterHotKey(Handle,1,mods,(uint)(value & Keys.KeyCode));
        if (registered) s.Shortcut=value;
        return registered;
    }

    void CancelRecord()
    {
        recording=false;
        RefreshState();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys data)
    {
        if (!recording) return base.ProcessCmdKey(ref msg,data);
        Keys k=data & Keys.KeyCode;
        if (k==Keys.Escape) { CancelRecord(); return true; }
        if (k==Keys.ControlKey || k==Keys.Menu || k==Keys.ShiftKey || k==Keys.LWin || k==Keys.RWin) return true;
        bool ok=Bind(data);
        if (!ok) Bind(s.Shortcut);
        CancelRecord();
        if (!ok) feedback.Text="That shortcut is unavailable. Try another.";
        return true;
    }

    protected override void WndProc(ref Message msg)
    {
        if (msg.Msg==0x312 && msg.WParam.ToInt32()==1)
        {
            if (recording) CancelRecord();
            else if (!selecting) Toggle(this,EventArgs.Empty);
            return;
        }
        base.WndProc(ref msg);
    }

    async void SelectTarget(bool pick, bool preview=false)
    {
        if (preview && (s.Colour==0 || s.Area.Width<=0 || s.Area.Height<=0 ||
            !SystemInformation.VirtualScreen.Contains(s.Area)))
        { feedback.Text="Pick a colour and select a valid area first."; return; }
        recording=false;
        selecting=true;
        Hide();
        string error=null;
        try
        {
            await System.Threading.Tasks.Task.Delay(220);
            using (var overlay = new Selector(pick))
                if (preview)
                {
                    overlay.Preview(s.Area,Color.FromArgb(s.Colour),(int)tolerance.Value);
                    overlay.ShowDialog();
                }
                else if (overlay.ShowDialog()==DialogResult.OK)
                {
                    if (pick) { Color sample = overlay.Sample; s.Colour=sample.ToArgb(); }
                    else s.Area=overlay.Area;
                }
        }
        catch (Exception ex) { error=ex.Message; }
        finally { Show(); Activate(); selecting=false; RefreshState(); }
        if (error!=null) feedback.Text=error;
    }

    void Toggle(object sender,EventArgs e)
    {
        if (scanner!=null) { Stop(); return; }
        if (recording) { CancelRecord(); return; }
        if (!registered) { feedback.Text="Set a global toggle key first."; return; }
        if (s.Colour==0) { feedback.Text="Pick a target colour first."; return; }
        if (s.Area.Width<=0 || s.Area.Height<=0 || !SystemInformation.VirtualScreen.Contains(s.Area))
        { feedback.Text="Select an area on the current desktop."; return; }
        Save();
        try
        {
            scanner=new Scanner(s.Area);
            trigger=new Trigger();
            count=0;
            RefreshState();
            if (WindowState!=FormWindowState.Minimized && Bounds.IntersectsWith(s.Area))
                WindowState=FormWindowState.Minimized;
            clock.Restart();
            timer.Start();
        }
        catch (Exception ex) { Stop(); feedback.Text=ex.Message; }
    }

    void Stop()
    {
        timer.Stop();
        moving=false;
        timer.Interval=50;
        if (scanner!=null) scanner.Dispose();
        scanner=null;
        RefreshState();
        if (WindowState==FormWindowState.Minimized) WindowState=FormWindowState.Normal;
    }

    void CompleteMatch(Point point)
    {
        Desktop.Act(point,s.Action,moving);
        moving=false;
        timer.Interval=50;
        scanner.Completed();
        trigger.Completed(clock.ElapsedMilliseconds,s.Delay);
        feedback.Text=string.Format("{0}   ·   ({1}, {2})   ·   Matches {3}",action.Text,point.X,point.Y,++count);
    }

    void AdvanceTeleport()
    {
        // Separate the jump, small relative motion and return across timer ticks.
        Point current=Cursor.Position;
        if (Math.Abs(current.X-destination.X)>16 || Math.Abs(current.Y-destination.Y)>16)
            throw new Exception("Pointer moved away. Click cancelled.");
        switch (nudgePhase++)
        {
            case 0:
                if (current!=destination) throw new Exception("Cannot reach target.");
                int direction=destination.X+4 < Screen.FromPoint(destination).Bounds.Right ? 1 : -1;
                Desktop.SendMovement(new Point(destination.X+4*direction,destination.Y),false);
                break;
            case 1:
                Desktop.SendMovement(destination,false);
                break;
            case 2:
                // Pointer acceleration can leave a small residual offset.
                if (current!=destination) Desktop.SendMovement(destination,true);
                break;
            default:
                if (current!=destination) throw new Exception("Cannot return to target.");
                arrivedAt=clock.ElapsedMilliseconds;
                break;
        }
    }

    void AdvanceMovement()
    {
        long now=clock.ElapsedMilliseconds;
        if (arrivedAt < 0)
        {
            if (!s.Smooth) { AdvanceTeleport(); return; }
            long elapsed=now-started;
            Point next=Desktop.Interpolate(origin,destination,elapsed,s.Travel);
            if (s.MouseEvents)
            {
                // Allow extra ticks for acceleration. Correct any remaining rounding
                // error using an absolute mouse event, then verify before clicking.
                if (elapsed >= s.Travel+250)
                    throw new Exception("Pointer could not settle on the target.");
                Desktop.SendMovement(next,elapsed >= s.Travel+150);
            }
            else Desktop.Move(next);
            if (elapsed >= s.Travel && Cursor.Position==destination) arrivedAt=clock.ElapsedMilliseconds;
        }
        // Let the destination receive mouse-move and hover events before clicking.
        else if (Cursor.Position!=destination)
            throw new Exception("Pointer moved during hover. Click cancelled.");
        else if (s.Action==3 || now-arrivedAt >= s.Hover) CompleteMatch(destination);
    }

    void Tick(object sender,EventArgs args)
    {
        if (clock.ElapsedMilliseconds<350) return;
        if (WindowState!=FormWindowState.Minimized && Bounds.IntersectsWith(s.Area))
        { Stop(); feedback.Text="Stopped because the app overlaps the scan area."; return; }
        try
        {
            if (moving) { AdvanceMovement(); return; }
            Point? p=scanner.Scan(Color.FromArgb(s.Colour),s.Tolerance);
            if (!trigger.Ready(p.HasValue,s.Repeat,clock.ElapsedMilliseconds,s.Delay)) return;
            if ((!s.Smooth && !s.SmartTeleport) || s.Action==4) { CompleteMatch(p.Value); return; }
            origin=Cursor.Position;
            destination=p.Value;
            started=clock.ElapsedMilliseconds;
            arrivedAt=-1;
            moving=true;
            timer.Interval=15;
            if (!s.Smooth)
            {
                nudgePhase=0;
                Desktop.Move(destination);
            }
            feedback.Text="Moving to the match…";
        }
        catch (Exception ex) { Stop(); feedback.Text=ex.Message; }
    }
}
