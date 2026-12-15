using System;
using Box=System.Drawing.Rectangle;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Automation;
[assembly:AssemblyTitle("ABYSS launcher for ChatGPT")]
[assembly:AssemblyDescription("Liang's personal ChatGPT startup animation")]
[assembly:AssemblyVersion("3.5.0.0")]
[ComImport,Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IApplicationActivationManager {
    [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)]string id,[MarshalAs(UnmanagedType.LPWStr)]string args,uint flags,out uint pid);
}
class ChatWindow {
    internal const string AppId="OpenAI.Codex_2p2nqsd0c76g0!App";
    static readonly string Home=AppDomain.CurrentDomain.BaseDirectory;
    delegate bool WindowProc(IntPtr h,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowProc callback,IntPtr arg);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int cmd);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RECT rect);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int mode);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(uint pid);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder buf,int n);
    [StructLayout(LayoutKind.Sequential)]struct RECT{public int x,y,r,b;}
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out RECT r,int cb);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    internal static Box Frame(IntPtr h){
        RECT r;
        if(!Shown(h)||!Match(h))return Box.Empty;
        if(DwmGetWindowAttribute(h,9,out r,16)!=0&&!GetWindowRect(h,out r))return Box.Empty;
        if(r.r-r.x<300||r.b-r.y<190||r.x<=-30000||r.y<=-30000)return Box.Empty;
        var box=Box.FromLTRB(r.x,r.y,r.r,r.b);
        if(IsZoomed(h))box=Box.Intersect(box,System.Windows.Forms.Screen.FromHandle(h).WorkingArea);
        return box;
    }
    static volatile uint startedPID;
    internal static bool Match(IntPtr h){
        if(h==IntPtr.Zero||!IsWindowVisible(h))return false;
        uint pid;
        if(GetWindowThreadProcessId(h,out pid)==0||pid==0)return false;
        try{
            using(var p=Process.GetProcessById((int)pid)){
                if(!p.ProcessName.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase))return false;
            }
            var cls=new System.Text.StringBuilder(100);
            GetClassName(h,cls,100);
            return cls.ToString().StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal)||pid==startedPID;
        }catch{return false;}
    }
    internal static IntPtr Find(){
        IntPtr result=IntPtr.Zero;
        long best=0;
        EnumWindows(delegate(IntPtr h,IntPtr arg){
            if(!IsWindowVisible(h)||GetWindow(h,4)!=IntPtr.Zero)return true;
            var cls=new System.Text.StringBuilder(100);
            GetClassName(h,cls,100);
            if(!cls.ToString().StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal)){
                uint id;
                if(startedPID==0||GetWindowThreadProcessId(h,out id)==0||id!=startedPID)return true;
            }
            RECT r;
            if(!GetWindowRect(h,out r))return true;
            bool mini=IsIconic(h);
            if(!mini&&(r.r-r.x<300||r.b-r.y<190))return true;
            if(!Match(h))return true;
            long area=mini?1:(long)(r.r-r.x)*(r.b-r.y);
            if(area>best){best=area;result=h;}
            return true;
        },IntPtr.Zero);
        return result;
    }
    internal static bool Shown(IntPtr h){return h!=IntPtr.Zero&&!IsIconic(h);}
    // Read only the structure of this app's visible UI. Never fetch control names or values.
    internal static bool ControlsPresent(IntPtr h){
        if(!Match(h)||IsIconic(h))return false;
        try {
            var root=AutomationElement.FromHandle(h);
            
            var doc=root.FindFirst(TreeScope.Descendants,new AndCondition(System.Windows.Automation.Condition.TrueCondition,
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document)));
            if(doc==null)doc=root;
            if(doc.FindFirst(TreeScope.Descendants,new AndCondition(System.Windows.Automation.Condition.TrueCondition,
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),
                new PropertyCondition(AutomationElement.IsEnabledProperty,true)))!=null)return true;
            var buttons=doc.FindAll(TreeScope.Descendants,new AndCondition(System.Windows.Automation.Condition.TrueCondition,
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
                new PropertyCondition(AutomationElement.IsEnabledProperty,true)));
            return buttons.Count>=6;
        }catch{return false;}
    }
    internal static void Reveal(IntPtr h){
        if(!Match(h))return;
        if(IsIconic(h))ShowWindowAsync(h,9);
        SetForegroundWindow(h);
    }
    internal static bool InFront(){return Match(GetForegroundWindow());}
    internal static int Start(){
        try{
            Type cls=Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C"),true);
            var activation=(IApplicationActivationManager)Activator.CreateInstance(cls);
            uint pid;int hr=activation.ActivateApplication(AppId,null,0,out pid);
            if(hr>=0){
                startedPID=pid;
                if(pid!=0)AllowSetForegroundWindow(pid);
                return 0;
            }
        }catch(Exception){}
        try{
            Process.Start(new ProcessStartInfo(Path.Combine(Home,@"Backup\ChatGPT.lnk")){UseShellExecute=true,WindowStyle=ProcessWindowStyle.Normal});
            return 0;
        }catch(Exception){
            try{
                Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),@"shell:AppsFolder\"+AppId){UseShellExecute=false});
                return 0;
            }catch(Exception){return 4;}
        }
    }
}
class Abyss : Window {
    static readonly string Movie=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Abyss-Motion-2K.mp4");
    readonly MediaElement video=new MediaElement();
    readonly DispatcherTimer guard=new DispatcherTimer();
    readonly Stopwatch elapsed=new Stopwatch();
    static bool check;
    static int status=1;
    static Task<int> activation;
    bool done,opened,wasVisible,askedRestore,ready;
    double farthest;
    IntPtr client;
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    static void BeginStart(){
        if(activation!=null||check)return;
        activation=Task.Factory.StartNew<int>(ChatWindow.Start,CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default);
    }
    Task<bool> query;
    IntPtr queried;
    int hits;
    double next,readyAt=-1,windowAt=-1;
    void Poll(){
        if(check||wasVisible)return;
        double now=elapsed.Elapsed.TotalSeconds;
        if(now<next||exitAt>=0)return;
        next=now+.18;
        var h=ChatWindow.Find();
        if(h!=client){client=h;ready=false;askedRestore=false;hits=0;readyAt=-1;}
        if(h==IntPtr.Zero)return;
        if(windowAt<0)windowAt=now;
        if(!ChatWindow.Shown(h)){
            if(!askedRestore){ChatWindow.Reveal(h);askedRestore=true;}
            return;
        }
        if(exitAt>=0)return;
        if(now<2.3||ready)return;
        if(query!=null){
            if(!query.IsCompleted)return;
            if(queried==h&&query.Status==TaskStatus.RanToCompletion&&query.Result)hits++;
            else hits=0;
            query=null;
            if(hits>=2){ready=true;readyAt=now;return;}
        }
        queried=h;
        query=Task.Run<bool>(()=>ChatWindow.ControlsPresent(h));
    }
    void Record(int result){
        if(check)return;
        try{
            var text=String.Format(System.Globalization.CultureInfo.InvariantCulture,
                "ABYSS 3.5 existing={0} window={1:F2}s controls={2:F2}s extra={3:F2}s total={4:F2}s result={5}",
                wasVisible,windowAt,readyAt,extraTime,elapsed.Elapsed.TotalSeconds,result);
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LastStartup.txt"),text+" initial="+initial+" client="+tracked+" placements="+placements+" dragged="+dragged+" native="+Saved(System.Windows.Forms.Screen.PrimaryScreen.WorkingArea)+" actual="+ChatWindow.Frame(client)+" corrections="+corrections+" blend="+alphaOK+" draws="+renderCount);
        }catch{}
    }
    readonly Singularity fx=new Singularity();
    double exitAt=-1,extraTime;bool warmed;
    int renderCount;
    bool alphaOK;
    double lastDraw=-1;
    void Render(object sender,EventArgs e){
        if(done||exitAt<0)return;
        double u=elapsed.Elapsed.TotalSeconds-exitAt;
        if(u-lastDraw<.010)return;lastDraw=u;fx.Step(u);renderCount++;
        if(u>=Singularity.Open){if(stage.OpacityMask==null)stage.OpacityMask=fx.maskBrush;if(fx.Coverage>.015&&fx.Coverage<.98)alphaOK=true;}
    }
    void Sync(){
        double now=elapsed.Elapsed.TotalSeconds;
        if(exitAt>=0){
            Render(null,EventArgs.Empty);if(now-exitAt>=Singularity.Duration)Finish(renderCount>0&&alphaOK?0:11);
            return;
        }
        if(!opened||farthest<7.78)return;
        // If the embedded webview has no accessibility tree, allow the real client
        // to render in the foreground under the still-opaque, topmost animation.
                if(!check&&!wasVisible&&!ready){
            if(!warmed&&client!=IntPtr.Zero){
                warmed=true;
                if(IsActive&&!held)ChatWindow.Reveal(client);
            }
            if(farthest<12.8)return;
        }
        exitAt=now;extraTime=Math.Max(0,farthest-7.78);
        if(!check&&!held&&client!=IntPtr.Zero&&!wasVisible)ChatWindow.Reveal(client);
        fx.Step(0);
        CompositionTarget.Rendering+=Render;
    }
    void Handoff(){
        if(check)return;
        var h=ChatWindow.Find();
        if(h==IntPtr.Zero&&activation!=null)h=client;
        if(h!=IntPtr.Zero){
            ChatWindow.Reveal(h);Watch(h);
        }else if(activation==null)BeginStart();
    }
    void Finish(int result){
        if(done)return;
        if(held){Slide(System.Windows.Forms.Cursor.Position);Release();}if(pinned)Track();done=true;guard.Stop();CompositionTarget.Rendering-=Render;
        status=check?result:0;Record(result);
        try{Topmost=false;Handoff();}finally{
            try{video.Close();}catch{}
            Close();
        }
    }
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll",EntryPoint="GetWindowRect")] static extern bool ReadRect(IntPtr h,out FrameEdges r);
    [StructLayout(LayoutKind.Sequential)] struct FrameEdges{ public int x,y,r,b; }
    internal static void EnablePixels(){
        try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){}
    }
    static int Field(string v,string name){
        var m=System.Text.RegularExpressions.Regex.Match(v,"\""+name+"\"\\s*:\\s*(-?[0-9]+)");
        if(!m.Success)throw new FormatException();
        return int.Parse(m.Groups[1].Value);
    }
    internal static Box Saved(Box work){
        try{
            var file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex",".codex-global-state.json");
            string block="";
            using(var fs=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            using(var reader=new StreamReader(fs)){
                var data=new char[8192];
                for(int i=0;i<128;i++){
                    int n=reader.Read(data,0,data.Length);
                    if(n==0)break;
                    block+=new string(data,0,n);
                    var matched=System.Text.RegularExpressions.Regex.Match(block,"\"electron-main-window-bounds\"\\s*:\\s*\\{[^{}]{1,512}\\}");
                    if(matched.Success){
                        string obj=matched.Value;
                        int x=Field(obj,"x"),y=Field(obj,"y"),w=Field(obj,"width"),h=Field(obj,"height");
                        if(w<300||h<190||w>16384||h>16384||x< -64000||x>64000||y< -64000||y>64000)break;
                        var rect=new Box(x,y,w,h);
                        var monitor=System.Windows.Forms.Screen.FromRectangle(rect);
                        var area=monitor.WorkingArea;
                        if(System.Text.RegularExpressions.Regex.IsMatch(obj,"\"isMaximized\"\\s*:\\s*true"))return area;
                        double dpi=VisualTreeHelper.GetDpi(new Border()).DpiScaleX;
                        if(monitor.Primary&&dpi>.5&&dpi<4){
                            rect=new Box((int)Math.Round(x*dpi),(int)Math.Round(y*dpi),(int)Math.Round(w*dpi),(int)Math.Round(h*dpi));
                        }
                        if(Box.Intersect(rect,area).Width>250&&Box.Intersect(rect,area).Height>150)return rect;
                        break;
                    }
                    if(block.Length>700)block=block.Substring(block.Length-700);
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(FormatException){}catch(OverflowException){}
        return LastFrame(work);
    }
    static Box DefaultFrame(Box work){
        int ww=Math.Min(1090,work.Width*9/10),hh=Math.Min(760,work.Height*9/10);
        return new Box(work.X+(work.Width-ww)/2,work.Y+(work.Height-hh)/2,ww,hh);
    }
    readonly Canvas stage=new Canvas(){ClipToBounds=true,Background=new SolidColorBrush(Color.FromRgb(3,3,6))};
    internal static Size Fit(double w,double h){
        double scale=Math.Min(w/1920.0,h/1440.0);
        return new Size(2560*scale,1440*scale);
    }
    void LayoutFilm(){
        double w=stage.ActualWidth,h=stage.ActualHeight;
        if(w<1||h<1)return;
        var f=Fit(w,h);
        video.Width=f.Width;video.Height=f.Height;fx.ClipToBounds=true;fx.Width=w;fx.Height=h;fx.maskBrush.ViewportUnits=BrushMappingMode.Absolute;fx.maskBrush.Viewport=new Rect(0,0,w,h);fx.filmHeight=f.Height;
        Canvas.SetLeft(video,(w-f.Width)/2);Canvas.SetTop(video,(h-f.Height)/2);
    }
    Box initial,tracked;
    IntPtr hwnd;
    double discover;
    int placements;
    void Place(Box bounds){
        if(hwnd==IntPtr.Zero||bounds.Width<1||bounds.Height<1)return;
        FrameEdges r;
        if(ReadRect(hwnd,out r)&&r.x==bounds.X&&r.y==bounds.Y&&r.r==bounds.Right&&r.b==bounds.Bottom)return;
        if(SetWindowPos(hwnd,new IntPtr(-1),bounds.X,bounds.Y,bounds.Width,bounds.Height,0x10))placements++;
    }
    internal static Box LastFrame(Box work){
        try{
            var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LastStartup.txt");
            string content=File.ReadAllText(path);
            var m=System.Text.RegularExpressions.Regex.Match(content,@"client=\{X=(-?\d+),Y=(-?\d+),Width=(\d+),Height=(\d+)\}");
            if(m.Success){
                var b=new Box(int.Parse(m.Groups[1].Value),int.Parse(m.Groups[2].Value),int.Parse(m.Groups[3].Value),int.Parse(m.Groups[4].Value));
                if(b.Width>=300&&b.Height>=190&&b.Width<16384&&b.Height<16384&&System.Windows.Forms.Screen.FromRectangle(b).Bounds.Contains(b))return b;
            }
        }catch{}
        return DefaultFrame(work);
    }
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    bool held,dragged,pinned; int corrections;
    System.Drawing.Point press;
    Box anchor,desired;
    IntPtr aligned;
    int insetX,insetY;
    double sent=-1;
    void Press(System.Drawing.Point pt){
        if(check||done||held||IsZoomed(client))return;
        FrameEdges r;
        if(!ReadRect(hwnd,out r))return;
        anchor=Box.FromLTRB(r.x,r.y,r.r,r.b);
        press=pt;held=true;
    }
    void Slide(System.Drawing.Point pt){
        if(!held||done)return;
        int dx=pt.X-press.X,dy=pt.Y-press.Y;
        if(Math.Abs(dx)<4&&Math.Abs(dy)<4&&!dragged)return;
        if(client!=IntPtr.Zero&&IsZoomed(client)){held=false;return;}
        dragged=true;pinned=true;
        var size=tracked.IsEmpty?anchor:tracked;
        var box=new Box(anchor.X+dx,anchor.Y+dy,size.Width,size.Height);
        var area=System.Windows.Forms.Screen.FromRectangle(box).WorkingArea;
        box.X=Math.Max(area.Left+100-box.Width,Math.Min(area.Right-100,box.X));
        box.Y=Math.Max(area.Top,Math.Min(area.Bottom-55,box.Y));
        desired=box;
        
        Place(box);
    }
    void Release(){
        held=false;
        if(IsMouseCaptured)ReleaseMouseCapture();
    }
    void ApplyDrag(Box rect,double now){
        if(rect.IsEmpty||IsZoomed(client)){pinned=false;Release();if(!rect.IsEmpty)Place(rect);return;}
        FrameEdges raw;
        if(!ReadRect(client,out raw))return;
        // DWM omits invisible resize margins. Measure once, not while the compositor lags.
        if(aligned!=client){
            aligned=client;
            insetX=rect.Left-raw.x;insetY=rect.Top-raw.y;
            if(Math.Abs(insetX)>40||Math.Abs(insetY)>40){insetX=insetY=0;}
        }
        if(!dragged && !System.Windows.Forms.Screen.FromRectangle(desired).WorkingArea.IntersectsWith(new Box(desired.X,desired.Y,rect.Width,rect.Height))){
            pinned=false;Place(rect);return;
        }
        desired.Size=rect.Size;
        int x=desired.X-insetX,y=desired.Y-insetY;
        if((raw.x!=x||raw.y!=y)&&(held||now-sent>.06)){
            sent=now;corrections++;
            if(!SetWindowPos(client,IntPtr.Zero,x,y,0,0,0x4015)){
                pinned=false;Release();Place(rect);return;
            }
        }
        tracked=desired;
        Place(desired);
    }

    void Track(){
        if(check||done)return;
        double time=elapsed.Elapsed.TotalSeconds;
        var rect=ChatWindow.Frame(client);
        if(rect.IsEmpty&&time>=discover){
            discover=time+.047;
            var h=ChatWindow.Find();
            rect=ChatWindow.Frame(h);
            if(!rect.IsEmpty&&h!=client){client=h;ready=false;hits=0;askedRestore=false;readyAt=-1;}
        }
        if(!rect.IsEmpty){
            if(windowAt<0)windowAt=time;
            tracked=rect;if(pinned)ApplyDrag(rect,time);else Place(rect);
        }
    }
    static readonly string positionFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LastWindow.txt");
    static Box Remembered(Box fallback){
        try{
            var a=File.ReadAllText(positionFile).Trim().Split(',');
            if(a.Length!=4)return fallback;
            var r=new Box(int.Parse(a[0]),int.Parse(a[1]),int.Parse(a[2]),int.Parse(a[3]));
            if(r.Width<300||r.Height<190||r.Width>16384||r.Height>16384||Math.Abs((long)r.X)>64000||Math.Abs((long)r.Y)>64000)return fallback;
            var area=System.Windows.Forms.Screen.FromRectangle(r).WorkingArea;
            if(Box.Intersect(r,area).Width>=100&&r.Top>=area.Top&&r.Top<=area.Bottom-55)return r;
        }catch{}
        return fallback;
    }
    static void Remember(Box r){
        if(r.IsEmpty)return;
        try{
            string temp=positionFile+"."+Process.GetCurrentProcess().Id+".tmp";
            File.WriteAllText(temp,String.Join(",",r.X,r.Y,r.Width,r.Height));
            if(File.Exists(positionFile))File.Replace(temp,positionFile,null);else File.Move(temp,positionFile);
        }catch{}
    }
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
    [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int attr,out FrameEdges r,int cb);
    static int Observe(IntPtr h){
        uint pid;
        if(h==IntPtr.Zero||GetWindowThreadProcessId(h,out pid)==0||!ChatWindow.Match(h))return 0;
        bool first;
        using(var gate=new Mutex(true,@"Local\Liang.Abyss.LastWindow."+pid+"."+h,out first)){
            if(!first)return 0;
            Box last=Box.Empty,written=Box.Empty;
            while(IsWindowVisible(h)){
                uint owner;
                if(GetWindowThreadProcessId(h,out owner)==0||owner!=pid)break;
                if(!IsIconic(h)){
                    FrameEdges e;
                    if(DwmGetWindowAttribute(h,9,out e,16)==0 && e.x> -30000 && e.y> -30000 && e.r-e.x>=300 && e.b-e.y>=190){
                        var r=Box.FromLTRB(e.x,e.y,e.r,e.b);
                        if(IsZoomed(h))r=Box.Intersect(r,System.Windows.Forms.Screen.FromHandle(h).WorkingArea);
                        if(r==last&&r!=written){Remember(r);written=r;}
                        last=r;
                    }
                }
                Thread.Sleep(90);
            }
            if(last!=written)Remember(last);
        }
        return 0;
    }
    static void Watch(IntPtr h){
        if(h==IntPtr.Zero)return;
        try{
            var p=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--remember "+h.ToInt64()){
                UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden,CreateNoWindow=true};
            using(Process child=Process.Start(p)){}
        }catch{}
    }

    Abyss(){
        Title="ChatGPT · ABYSS";WindowStyle=WindowStyle.None;
        ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;stage.Opacity=.996;
        ShowInTaskbar=false;ShowActivated=!check;
        WindowStartupLocation=WindowStartupLocation.Manual;
        var work=System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
        var bounds=check?Box.Empty:ChatWindow.Frame(ChatWindow.Find());
        if(bounds.IsEmpty){
            bounds=Saved(work);
            if(!check){
                try{
                    var log=File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LastStartup.txt"));
                    var last=LastFrame(work);
                    if(log.Contains(" result=0 ") && (log.Contains(" native="+bounds+" ")||
                        (log.StartsWith("ABYSS 3.4 ") && log.Contains(" initial="+bounds+" ") && log.Contains(" client="+last+" "))))
                        bounds=last;
                }catch(IOException){}catch(UnauthorizedAccessException){}
                bounds=Remembered(bounds);pinned=true;desired=bounds;
            }
        }
        initial=bounds;
        if(check){Left=-30000;Top=-30000;Opacity=0;}
        else{Left=bounds.X;Top=bounds.Y;Topmost=true;}
        Width=bounds.Width;Height=bounds.Height;
        SourceInitialized+=delegate{
            hwnd=new WindowInteropHelper(this).Handle;if(!check)Place(bounds);
        };
        video.LoadedBehavior=MediaState.Manual;
        video.UnloadedBehavior=MediaState.Close;video.IsMuted=true;video.Stretch=Stretch.Uniform;stage.Children.Add(video);stage.Children.Add(fx);Content=stage;stage.SizeChanged+=delegate{LayoutFilm();};
        video.MediaOpened+=delegate{
            opened=video.NaturalVideoWidth>0&&video.NaturalVideoHeight>0;
            if(check&&(!opened||video.NaturalVideoWidth!=2560||video.NaturalVideoHeight!=1440))Finish(5);
        };
        video.MediaEnded+=delegate{Finish(6);};
        video.MediaFailed+=delegate{Finish(3);};
        guard.Interval=TimeSpan.FromMilliseconds(16);
        guard.Tick+=delegate{
            if(done)return;
            farthest=Math.Max(farthest,video.Position.TotalSeconds);
            if((!opened&&elapsed.Elapsed.TotalSeconds>3.5)||elapsed.Elapsed.TotalSeconds>19){Finish(2);return;}
            if(held){
                Slide(System.Windows.Forms.Cursor.Position);
                if((GetAsyncKeyState(1)&0x8000)==0)Release();
            }
            Track();
            if(exitAt<0)Poll();
            Sync();
        };
        PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.Key==Key.Escape||e.Key==Key.Space||e.Key==Key.Enter){e.Handled=true;Finish(0);}
        };
        PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
            Press(System.Windows.Forms.Cursor.Position);
            if(held){CaptureMouse();e.Handled=true;}
        };
        PreviewMouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e){
            if(held){Slide(System.Windows.Forms.Cursor.Position);Release();Track();e.Handled=true;}
        };
        Closed+=delegate{guard.Stop();if(!done){done=true;status=0;Handoff();try{video.Close();}catch{}}};
        Loaded+=delegate{
            elapsed.Start();
            if(!check){
                Activate();
                client=ChatWindow.Find();
                wasVisible=ChatWindow.Shown(client);Place(bounds);Track();
                if(!wasVisible)BeginStart();
            }
            guard.Start();video.Source=new Uri(Movie,UriKind.Absolute);video.Play();
        };
    }
    [STAThread]static int Main(string[] args){
        EnablePixels();
        long target;
        if(args.Length==2&&args[0]=="--remember"&&long.TryParse(args[1],out target)){
            try{return Observe(new IntPtr(target));}catch{return 1;}
        }
        check=args.Length==1&&args[0]=="--check";
        if(!File.Exists(Movie))return check?7:ChatWindow.Start();
        try{
            bool first;
            using(var gate=new Mutex(true,@"Local\Liang.Blackwall.Abyss.736c9616"+(check?".Test":""),out first)){
                if(!first)return check?8:0;
                try{
                    var app=new Application();
                    app.Run(new Abyss());
                    if(!check&&activation!=null&&activation.Wait(4000)&&activation.Result!=0){
                        MessageBox.Show("Please open ChatGPT from the Start menu.","ABYSS",MessageBoxButton.OK,MessageBoxImage.Warning);return 4;
                    }
                }finally{gate.ReleaseMutex();}
            }
            return status;
        }catch(Exception){
            if(check)return 9;
            ChatWindow.Reveal(ChatWindow.Find());
            return activation==null?ChatWindow.Start():1;
        }
    }
}















