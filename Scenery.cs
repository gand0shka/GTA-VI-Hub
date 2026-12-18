// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Launch;

public sealed class Scenery : FrameworkElement
{
    public static readonly DependencyProperty ProgressProperty=DependencyProperty.Register(
        nameof(Progress),typeof(double),typeof(Scenery),new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
    public double Progress {get=>(double)GetValue(ProgressProperty);set=>SetValue(ProgressProperty,value);}
    int scene;
    // The local beam points left. Keep even its upper edge below the lantern.
    internal double BeamAngle => -5-31*Progress;
    Canvas? art;
    Brush? sky;
    static Color ColorOf(string hex)=>(Color)ColorConverter.ConvertFromString(hex);
    public int Scene {
        get=>scene;
        set {
            scene=value;
            art=(Canvas)((DataTemplate)FindResource(new[]{"PalmsArt","CoastArt","RoadArt"}[scene])).LoadContent();
            var colors=new[]{("#100F20","#47224E","#DE626C"),("#061426","#103254","#337D96"),("#1D111A","#552437","#ED8343")}[scene];
            var gradient=new LinearGradientBrush{StartPoint=new Point(.5,0),EndPoint=new Point(.5,1)};
            gradient.GradientStops.Add(new GradientStop(ColorOf(colors.Item1),0));
            gradient.GradientStops.Add(new GradientStop(ColorOf(colors.Item2),.53));
            gradient.GradientStops.Add(new GradientStop(ColorOf(colors.Item3),.92));
            gradient.Freeze();sky=gradient;
            InvalidateVisual();
        }
    }
    protected override void OnRender(DrawingContext dc)
    {
        if(art==null || ActualWidth<=0 || ActualHeight<=0)return;
        double t=Progress, w=art.Width, scale=Math.Min(ActualWidth/w,ActualHeight/295);
        double h=ActualHeight/scale;
        dc.DrawRectangle(sky,null,new Rect(RenderSize));
        dc.PushTransform(new TranslateTransform((ActualWidth-w*scale)/2,ActualHeight-132*scale));
        dc.PushTransform(new ScaleTransform(scale,scale));
        void Layer(int i,double x=0,double y=0,double alpha=1){
            var p=(Path)art.Children[i];
            dc.PushTransform(new TranslateTransform(x,y));
            dc.PushOpacity(alpha*p.Opacity);
            Pen? pen=p.Stroke==null?null:new Pen(p.Stroke,p.StrokeThickness);
            if(pen!=null && p.StrokeDashArray.Count>0)pen.DashStyle=new DashStyle(p.StrokeDashArray,0);
            dc.DrawGeometry(p.Fill,pen,p.Data);
            dc.Pop();dc.Pop();
        }
        void Disc(double x,double y,double r)=>dc.DrawEllipse(((Ellipse)art.Children[0]).Fill,null,new Point(x,y),r,r);
        double ease=1-Math.Pow(1-t,3);
        if(scene==0){
            Disc(170,63+32*ease,68);
            Layer(1,-30,20*ease);
            Layer(2,0,9*(1-ease));Layer(3,0,9*(1-ease),ease);
            Layer(4);
            Layer(5,24*(1-ease));
            dc.PushTransform(new TranslateTransform(255,32));
            dc.PushTransform(new ScaleTransform(-.75,.75));
            Layer(5,18*(1-ease));dc.Pop();dc.Pop();
        }else if(scene==1){
            Layer(1);Layer(5);
            var stars=new Random(31);
            for(int j=0;j<52;j++)
                dc.DrawEllipse(Brushes.LightSteelBlue,null,new Point(stars.NextDouble()*390,-stars.NextDouble()*(h-132)),.38,.38);
            Disc(220,65-14*ease,40);
            Layer(2);Layer(3);Layer(4,4*Math.Sin(t*10),0,.72+.22*Math.Cos(t*12));
            Layer(6);Layer(7);Layer(8);
            dc.PushTransform(new RotateTransform(BeamAngle,329,36));
            dc.PushTransform(new ScaleTransform(2.4,1.05,329,36));
            Layer(10);dc.Pop();dc.Pop();
            Layer(9);
        }else{
            Disc(193,76-12*ease,63);
            Layer(1);Layer(2);Layer(3);Layer(5);Layer(6);
            double distance=3*t+5*t*t;
            for(int k=0;k<16;k++){
                double z=k+1-(distance%1);
                if(z<.46)continue;
                double near=Math.Min(52,24/z),far=24/(z+.46);
                dc.DrawLine(new Pen(Brushes.Wheat,near*.085),new Point(193,84+far),new Point(193,84+near));
            }
            for(int k=0;k<5;k++){
                double z=k+1-((distance/3)%1);
                double s=.85/Math.Max(.3,z),x=193+104*s,y=84+32*s;
                var pen=new Pen(((Path)art.Children[7]).Stroke,2.4*s);
                dc.DrawLine(pen,new Point(x,y),new Point(x,y-98*s));
                dc.DrawLine(pen,new Point(x-14*s,y-89*s),new Point(x+14*s,y-89*s));
            }
        }
        dc.Pop();dc.Pop();
        if(ActualWidth>w*scale){
            double side=(ActualWidth-w*scale)/2;
            var shade=new LinearGradientBrush(ColorOf("#101315"),Colors.Transparent,0);
            dc.DrawRectangle(Brushes.Black,null,new Rect(0,0,side,ActualHeight));
            dc.DrawRectangle(Brushes.Black,null,new Rect(ActualWidth-side,0,side,ActualHeight));
            dc.DrawRectangle(shade,null,new Rect(side,0,48,ActualHeight));
            dc.PushTransform(new ScaleTransform(-1,1,ActualWidth/2,0));
            dc.DrawRectangle(shade,null,new Rect(side,0,48,ActualHeight));dc.Pop();
        }
    }
}
