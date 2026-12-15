using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
class Singularity : FrameworkElement {
    class Shard { public double X,Y,V,B,Life,Seed; }
    readonly Shard[] pieces=new Shard[650];
        readonly SolidColorBrush[,] inks=new SolidColorBrush[3,32];
    readonly Pen[,] pens=new Pen[2,32];
    static int Power(double x){return (int)(Math.Max(0,Math.Min(1,x))*31);}
    static double Glint(double t,double start,double length){
        double q=(t-start)/length;
        return S(q*4)*(1-S((q-.38)/.62));
    }
    readonly GeometryGroup braid=new GeometryGroup(){FillRule=FillRule.Nonzero};
    void BuildBraid(){
        for(int j=0;j<6;j++){
            var path=Geometry.Parse("M 154.5,22.37 A 62.8,62.8 0 0 0 46,65.45 L 46,126.85 Q 46,132.1 50.55,134.73 L 128,179.45 L 128,160.97 L 62,122.87 L 62,65.45 A 46.8,46.8 0 0 1 139.6,30.21 Z").Clone();
            path.Transform=new RotateTransform(j*60,128,128);
            braid.Children.Add(path);
        }
        braid.Freeze();
    }
    Point Along(double s,double off){
        double r=54.8+off;
        if(s<126){
            double a=-Math.PI+(126-s)/54.8;
            return new Point(108.8+r*Math.Cos(a),65.45+r*Math.Sin(a));
        }
        double bend=187.6+.57735*off;
        if(s<bend)return new Point(54-off,65.45+s-126);
        return new Point(54-off+.8660254*(s-bend),65.45+bend-126+.5*(s-bend));
    }
    void Trace(DrawingContext dc,Pen pen,double a,double b,double off){
        if(b<=a)return;
        var path=new StreamGeometry();
        using(var c=path.Open()){
            c.BeginFigure(Along(a,off),false,false);
            for(double i=a+1;i<b;i++)c.LineTo(Along(i,off),true,true);
            c.LineTo(Along(b,off),true,true);
        }
        path.Freeze();dc.DrawGeometry(null,pen,path);
    }
    Pen Wire(double a,byte g,byte b,double width){
        Pen p=new Pen(new SolidColorBrush(Color.FromArgb((byte)(255*Math.Min(1,a)),255,g,b)),width);
        p.Freeze();return p;
    }
    void Signal(DrawingContext dc,double t,double fade){
        double strength=S((time-.23)/.30)*(1-S((time-1.51)/.22))*(1-fade);
        if(strength<.01)return;
        double flash=Glint(time,.816,.104)+.65*Glint(time,.965,.059)+Glint(time,1.316,.095)+.75*Glint(time,1.475,.076)+.54*Glint(time,1.548,.06);
        dc.PushClip(braid);
        for(int j=0;j<6;j++){
            dc.PushTransform(new RotateTransform(60*j,128,128));
            double head=((time*317+j*49+(j%2)*115)%326);
            double p=strength*(.54+.46*(.5+.5*Math.Cos(j*3+time*15)));
            double power=p*(.64+.64*flash);
            double off=j%2==0?4.5:-4.5;
            double end=Math.Min(262,head);
            Trace(dc,Wire(.32*power,0,27,3),Math.Max(5,head-62),end,off);
            Trace(dc,Wire(.88*power,16,42,.85),Math.Max(5,head-49),end,off);
            Trace(dc,Wire(power,201,205,.32),Math.Max(5,head-19),end,off);
            for(int k=0;k<18;k++){
                int id=j*53+k*157;
                double u=6+(id*37%245);
                double lane=((id*13)%23-11)*.51;
                double f=(.5+.5*Math.Sin(41*time+id))*(.41+.59*flash);
                double alpha=p*(f+.42*flash);
                if(alpha<.085)continue;
                Trace(dc,Wire(alpha,16,39,.55),u,u+2+id%12,lane);
                if(k%3==0||flash>.43){
                    Trace(dc,Wire(alpha,184,186,.27),u+1,u+2+id%4,lane+1.05);
                    Trace(dc,Wire(.82*alpha,3,30,.29),u-2,u+id%6,lane-1.2);
                }
            }
            dc.Pop();
        }
        dc.Pop();
    }

    double Head(int j){
        int order=(3-j+6)%6;
        return (time-.94-order*.079)*274/.59;
    }
    GeometryGroup Remaining(){
        var group=new GeometryGroup(){FillRule=FillRule.Nonzero};
        for(int j=0;j<6;j++){
            double s=Head(j);
            if(s<=0){group.Children.Add(braid.Children[j]);continue;}
            if(s>=274)continue;
            var strip=new StreamGeometry();
            using(var ctx=strip.Open()){
                ctx.BeginFigure(Along(s,8.2),true,true);
                for(double k=s+.85;k<274;k+=.85)ctx.LineTo(Along(k,8.2),true,true);
                ctx.LineTo(Along(274,8.2),true,true);
                ctx.LineTo(Along(274,-8.2),true,true);
                for(double k=273.2;k>s;k-=.85)ctx.LineTo(Along(k,-8.2),true,true);
                ctx.LineTo(Along(s,-8.2),true,true);
            }
            strip.Transform=new RotateTransform(60*j,128,128);group.Children.Add(strip);
        }
        group.Freeze();return group;
    }
    void Tail(DrawingContext dc,double s,double a,double radius,double length,byte g,byte b){
        double start=Math.Max(3,s-length),end=Math.Min(271,s+3);
        if(end<=start)return;
        var shape=new StreamGeometry();
        using(var ctx=shape.Open()){
            ctx.BeginFigure(Along(start,0),true,true);
            for(double k=start;k<end;k+=.75)ctx.LineTo(Along(k,radius*S((k-start)/(end-start))),true,true);
            ctx.LineTo(Along(end,radius),true,true);
            ctx.LineTo(Along(end,-radius),true,true);
            for(double k=end;k>start;k-=.75)ctx.LineTo(Along(k,-radius*S((k-start)/(end-start))),true,true);
        }
        shape.Freeze();dc.DrawGeometry(new SolidColorBrush(Color.FromArgb((byte)(255*a),255,g,b)),null,shape);
    }
    void Reverse(DrawingContext dc){
        dc.PushClip(braid);
        for(int j=0;j<6;j++){
            double s=Head(j);if(s<=0||s>337)continue;
            dc.PushTransform(new RotateTransform(60*j,128,128));
            double a=S(s/24)*(1-S((s-251)/68));
            
            Tail(dc,s,a*.36,8,48,4,31);
            Tail(dc,s,a*.52,5.5,68,8,35);
            Tail(dc,s,a*.92,2.4,74,33,55);
            Tail(dc,s,a,1.04,55,220,213);
            for(int n=0;n<12;n++){
                double q=s-((n*31+j*17)%54);
                Trace(dc,Wire(a*(.51+.41*Math.Cos(n+time*59)),45,68,.48),Math.Max(4,q),Math.Min(270,q+7),((n*13)%15-7)*.91);
            }
            dc.Pop();
        }
        dc.Pop();
    }

    void Weave(DrawingContext dc,double size,double t){
        double pulse=Glint(time,.851,.116)+.57*Glint(time,1.006,.082);
        double shine=S((t-.42)/.63), fade=S((t-1.16)/.36);
        double pos=(time-.60)*1.61; if(time>1.22)pos=1.35-(time-1.22)*2.45;
        var b=new LinearGradientBrush(){StartPoint=new Point(0,.03),EndPoint=new Point(1,.97)};
        for(int j=0;j<=48;j++){
            double u=j/48.0;
            double k=.5+.5*Math.Cos(8.2*u);
            double line=Math.Exp(-Math.Pow((u-pos)/.036,2));
            double band=Math.Exp(-Math.Pow((u-pos)/.145,2));
            double light=Math.Min(1,.11*k+shine*(.12+.32*k*k)+.41*band+.33*line+pulse*.25);
            double a=S(t/.094)*(1-fade)*(.98-.43*S((t-.96)/.29))*(1-S((fade-u+.04)/.47));
            b.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255*a),(byte)(198+56*light),(byte)(5+241*light),(byte)(29+219*light)),u));
        }
        b.Freeze();
        dc.PushTransform(new ScaleTransform(size/256,size/256));
        dc.PushTransform(new TranslateTransform(-128,-128));
        if(pulse>.01){
            dc.PushTransform(new TranslateTransform(1.8*pulse,0));
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb((byte)(pulse*133),255,8,46)),null,braid);
            dc.Pop();
        }
        if(time>.94)dc.PushClip(Remaining());dc.DrawGeometry(b,null,braid);Signal(dc,t,fade);if(time>.94){dc.Pop();Reverse(dc);}dc.Pop();dc.Pop();
    }
    readonly SolidColorBrush coal=new SolidColorBrush(Color.FromRgb(4,3,8));
    readonly SolidColorBrush spark=new SolidColorBrush(Color.FromRgb(255,46,75));
    readonly SolidColorBrush rose=new SolidColorBrush(Color.FromRgb(255,152,157));
    readonly SolidColorBrush pearl=new SolidColorBrush(Color.FromRgb(248,243,244));
    readonly RadialGradientBrush glow=new RadialGradientBrush(Color.FromArgb(138,223,9,42),Color.FromArgb(0,156,0,19));
    internal double filmHeight, time=-1;
    internal static double S(double t){return t<=0?0:t>=1?1:t*t*(3-2*t);}
    internal static double Fade(double t){return 1-S((t-1.06)/.53);}
    internal Singularity(){
        IsHitTestVisible=false; InitWall();
        BitmapSource bmp;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("knot")){
            bmp=new FormatConvertedBitmap(BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad),PixelFormats.Bgra32,null,0);
            bmp.Freeze();
        }
                for(int c=0;c<3;c++)for(int i=0;i<32;i++){
            var color=c==0?spark.Color:c==1?rose.Color:pearl.Color;
            color.A=(byte)(255*i/31);
            inks[c,i]=new SolidColorBrush(color);inks[c,i].Freeze();
            if(c!=2){pens[c,i]=new Pen(inks[c,i],1.35);pens[c,i].Freeze();}
        }
        RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        int w=bmp.PixelWidth,h=bmp.PixelHeight;
        byte[] data=new byte[w*h*4];bmp.CopyPixels(data,w*4,0);
                BuildBraid(); Random r=new Random(571);
        for(int i=0;i<pieces.Length;i++){
            int x,y;
            do{x=r.Next(w);y=r.Next(h);}while(data[(x+w*y)*4+3]<130);
            pieces[i]=new Shard(){X=(x+.5)/w-.5,Y=(y+.5)/h-.5,V=r.NextDouble(),B=r.NextDouble(),Life=r.NextDouble(),Seed=r.NextDouble()};
        }
    }
    public const double Duration=2.12, Open=1.20;
    const int MW=512,MH=320;
    readonly byte[] field=new byte[MW*MH*4],fire=new byte[MW*MH*4];
    readonly float[] distance=new float[MW*MH],power=new float[MW*MH];
    readonly WriteableBitmap matte=new WriteableBitmap(MW,MH,96,96,PixelFormats.Pbgra32,null);
    readonly WriteableBitmap rim=new WriteableBitmap(MW,MH,96,96,PixelFormats.Pbgra32,null);
    internal ImageBrush maskBrush;
    internal double Coverage=1;
    void InitWall(){
        maskBrush=new ImageBrush(matte){Stretch=Stretch.Fill};
        var rng=new Random(731);
        for(int x=0;x<MW;x++){
            double column=rng.NextDouble()-.5;
            double band=.014*Math.Sin(x*.145)+.012*Math.Sin(x*.31);
            for(int y=0;y<MH;y++){
                int i=y*MW+x;
                double u=Math.Abs((x+.5)*2/MW-1),v=Math.Abs((y+.5)*2/MH-1);
                double r=Math.Sqrt(u*u+v*v),q=Math.Max(u,v);
                double d=r*.40+q*.60;
                double jag=.028*column+band+.018*Math.Sin(y*.19+x*.061)+.015*Math.Sin(.067*x-.08*y)+.004*(rng.NextDouble()-.5);
                distance[i]=(float)(d+Math.Min(1,r*3.4)*jag);
                power[i]=(float)((.36+.62*rng.NextDouble())*(.68+.38*column));
            }
        }
    }
    internal void Wall(double t){
        if(t<Open)return;
        double f=S((t-Open)/.91),radius=-.07+1.4*f;
        double strength=S(f/.13)*(1-S((f-.76)/.24));
        double flick=Glint(t,1.585,.115)+.55*Glint(t,1.752,.073);int total=0;
        for(int x=0;x<MW;x++){
            double shift=.009*Math.Sin(x*.45+t*10)+.004*Math.Sin(x*4+t*21);
            int line=(int)((t-Open)*(172+53*Math.Cos(x*.54)))+x*171;
            for(int y=0;y<MH;y++){
                int i=y*MW+x,k=i*4;
                double d=distance[i]-radius+shift;
                byte alpha=d<-.066?(byte)0:d>.045?(byte)255:(byte)(255*S((d+.066)/.111));
                field[k+3]=alpha;total+=alpha;
                if(d<-.058||d>.29){fire[k]=fire[k+1]=fire[k+2]=fire[k+3]=0;continue;}
                double off=flick*((y/5*17)%23-11)*.0024;double delta=d-.021-off;
                double edge=1/(1+delta*delta*6800);
                double glow=1/(1+delta*delta*208);
                double streak=d<.015?0:1-S((d-.015)/.238);
                int row=(y+line)&31;
                double code=(row<2?1.5:row<9?.63:row<21?.15:0)*(y%3==0?.54:1);
                double a=(1+flick*(y%7==0?1.18:.37))*strength*power[i]*(.32*glow+1.06*edge+.74*streak*code);
                double hot=Math.Max(0,a-.76)*.84;
                fire[k+3]=(byte)(255*Math.Min(1,a));
                fire[k+2]=fire[k+3];
                fire[k+1]=(byte)(255*Math.Min(1,.036*a+hot));
                fire[k]=(byte)(255*Math.Min(1,.121*a+hot));
            }
        }
        Coverage=total/(255.0*MW*MH);
        matte.WritePixels(new Int32Rect(0,0,MW,MH),field,MW*4,0);
        rim.WritePixels(new Int32Rect(0,0,MW,MH),fire,MW*4,0);
    }
    internal double MaskAt(int x,int y,int w,int h){
        if(time<Open)return 1;
        double px=Math.Max(0,(x+.5)*MW/w-.5),py=Math.Max(0,(y+.5)*MH/h-.5);
        int ix=(int)px,iy=(int)py,k=(iy*MW+ix)*4+3,r=ix==MW-1?0:4,b=iy==MH-1?0:MW*4;
        double u=px-ix,v=py-iy;
        return ((1-v)*((1-u)*field[k]+u*field[k+r])+v*((1-u)*field[k+b]+u*field[k+b+r]))/255;
    }
    internal void Step(double t){time=t;Wall(t);InvalidateVisual();}
    static Color Mix(double q,byte r,byte g,byte b){
        return Color.FromRgb((byte)(r+(251-r)*q),(byte)(g+(241-g)*q),(byte)(b+(245-b)*q));
    }
    protected override void OnRender(DrawingContext dc){
        double t=time/1.325,w=ActualWidth,h=ActualHeight;
        if(t<0||w<1||h<1)return;
        double cx=w/2,cy=h/2,y0=cy-filmHeight*516/1440,baseSize=filmHeight*202/1440;
        double lift=S((t-.17)/.55),swirl=S((t-.16)/1.36);
        double y=y0+(cy-y0)*lift;
        double growth=S((t-.31)/1.34);
        double size=baseSize*(1-.13*S(t/.16)+.53*lift)*Math.Pow(1.91*Math.Max(w,h)/(baseSize*1.40),growth);
        double turn=-swirl*78;
        dc.PushOpacity(S(t/.50));dc.DrawRectangle(coal,null,new Rect(0,0,w,h));dc.Pop();
        if(t<.51){
            dc.PushOpacity(S(t/.115));
            dc.DrawRectangle(coal,null,new Rect(cx-baseSize*.72,y0-.68*baseSize,1.44*baseSize,1.36*baseSize));dc.Pop();
        }
        dc.PushOpacity(.57*S(t/.23)*(1-S((t-.74)/.47)));
        dc.DrawEllipse(glow,null,new Point(cx,y),size*1.31,size*1.31);dc.Pop();
        if(t<.7){
            for(int i=0;i<230;i++){
                var a=pieces[i];double u=(t-a.Life*.235)/.37;
                if(u<=0||u>=1)continue;
                double sx=cx+w*(a.Seed-.5)*.83,sy=h*(.44+.47*a.V);
                double destX=cx+size*a.X,destY=y+size*a.Y;
                double progress=S(u);
                double px=sx+(destX-sx)*progress+Math.Sin(Math.PI*u)*(a.B-.5)*.061*w,py=sy+(destY-sy)*progress;
                
                dc.DrawLine(pens[i%6==0?1:0,Power(.89*Math.Sin(u*Math.PI))],new Point(px,py),new Point(px+(destX-sx)*.022*Math.Sin(Math.PI*u),py+(destY-sy)*.022*Math.Sin(Math.PI*u)));

            }
        }
        dc.PushTransform(new TranslateTransform(cx,y));
        dc.PushTransform(new RotateTransform(turn));
        Rect box=new Rect(-size/2,-size/2,size,size);
        double bright=.78*S((t-.42)/.63);
        if(t<1.53)Weave(dc,size,t);
        if(t>.83)for(int i=0;i<pieces.Length;i++){
            var a=pieces[i];
            double phase=.50+(.71*a.X+a.Y)/1.504;
            double life=(t-.835-.38*phase-.095*a.Life)/(.185+.23*a.B);
            if(life<=0||life>=1)continue;
            double angle=life*life*(a.V-.38)*.52,dx=Math.Cos(angle),dy=Math.Sin(angle);
            double spread=size*(1+life*life*(a.Seed+.3)*.48);
            double x=(a.X*dx-a.Y*dy)*spread,z=(a.X*dy+a.Y*dx)*spread;
            double d=(.52+1.25*a.B)*h/760;

            dc.DrawRectangle(inks[i%5==0?0:i%3==0?1:2,Power(.69*Math.Sin(Math.PI*life)*(1-S((t-1.14)/.30)))],null,new Rect(x,z,d*(1+a.Seed*3.3),d));

        }
        dc.Pop();dc.Pop();if(time>=Open)dc.DrawImage(rim,new Rect(0,0,w,h));
    }
}









