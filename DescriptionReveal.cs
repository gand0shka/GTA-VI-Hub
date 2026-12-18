// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Launch;

// Measure the wrapped text at its natural width. Reveal it without stretching glyphs.
public sealed class DescriptionReveal : Decorator
{
    public static readonly DependencyProperty ExpandedProperty=DependencyProperty.Register(
        nameof(Expanded),typeof(bool),typeof(DescriptionReveal),
        new PropertyMetadata(false,(d,e)=>((DescriptionReveal)d).Change((bool)e.NewValue)));
    public bool Expanded { get=>(bool)GetValue(ExpandedProperty); set=>SetValue(ExpandedProperty,value); }
    static readonly DependencyProperty ProgressProperty=DependencyProperty.Register(
        "Progress",typeof(double),typeof(DescriptionReveal),
        new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsMeasure));
    double Progress=>(double)GetValue(ProgressProperty);
    int revision;
    public DescriptionReveal(){ClipToBounds=true;}
    void Change(bool open)
    {
        int token=++revision;
        double from=Progress,to=open?1:0;
        BeginAnimation(ProgressProperty,null);
        SetValue(ProgressProperty,to);
        if(!IsLoaded || !SystemParameters.ClientAreaAnimation || Math.Abs(from-to)<.001)return;
        var motion=new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(180)){
            EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop
        };
        motion.Completed+=(_,_)=>{
            if(token!=revision || !IsLoaded || !Expanded)return;
            if(TemplatedParent is ListBoxItem row && row.IsSelected)row.BringIntoView();
        };
        BeginAnimation(ProgressProperty,motion);
    }
    protected override Size MeasureOverride(Size limit)
    {
        if(Child==null || Progress<=0)return new Size();
        Child.Measure(new Size(limit.Width,double.PositiveInfinity));
        return new Size(Child.DesiredSize.Width,Child.DesiredSize.Height*Progress);
    }
    protected override Size ArrangeOverride(Size size)
    {
        if(Child!=null){
            Child.Opacity=Progress;
            Child.Arrange(new Rect(0,0,size.Width,Child.DesiredSize.Height));
        }
        return size;
    }
}
