// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System.Windows;
using System.Windows.Controls;

namespace Launch;

public partial class Main
{
    void InitCompactLayout()
    {
        void Refresh()
        {
            bool small=HubRoot.ActualHeight is >0 and <620;
            bool panel=SettingsPane.IsVisible || ManagePane.IsVisible;
            RadioRow.Height=new GridLength(!small?132:panel?0:80);
            RadioHousing.Visibility=small && panel?Visibility.Collapsed:Visibility.Visible;
            Radio.IsEnabled=Library.IsEnabled && !installing && items.Count>0;
            RadioFrame.Margin=small?new Thickness(16,4,16,4):new Thickness(16,12,16,12);
            RadioTitle.LayoutTransform=small?new System.Windows.Media.ScaleTransform(.73,.73):System.Windows.Media.Transform.Identity;
            Dial.Margin=small?new Thickness(0):new Thickness(0,4,0,0);
            Dial.Height=small?25:36;
            Tune.Height=small?23:28;
            foreach(var scene in new[]{Coast,Palms,Road}){
                scene.LayoutTransform=small?new System.Windows.Media.ScaleTransform(.86,.61):System.Windows.Media.Transform.Identity;
                scene.Margin=new Thickness(0,small?-11:-12,0,0);
            }
            bool tiny=HubRoot.ActualHeight is >0 and <515;
            ThemeLabel.Visibility=tiny?Visibility.Collapsed:Visibility.Visible;
            TimingHint.Visibility=tiny?Visibility.Collapsed:Visibility.Visible;
            ThemePicker.Height=tiny?110:136;
            IntroTiming.Margin=tiny?new Thickness(0,10,0,10):new Thickness(0,24,0,16);
            SettingsActions.Margin=new Thickness(0,tiny?8:16,0,0);
            SettingsActions.Padding=new Thickness(0,tiny?8:16,0,0);
            LibraryToolbar.Height=new GridLength(small?54:68);
            LibraryFooter.Height=new GridLength(small?88:104);
            ActionsBar.Margin=new Thickness(24,0,24,small?6:16);
        }
        HubRoot.SizeChanged+=(_,_)=>Refresh();
        SettingsPane.IsVisibleChanged+=(_,_)=>Refresh();
        ManagePane.IsVisibleChanged+=(_,_)=>Refresh();
        Library.IsEnabledChanged+=(_,_)=>Refresh();
    }

    void InitNavigation()
    {
        var sections=new[]{(GeneralTab,GeneralPage),(VisualTab,VisualPage),(FilesTab,FilesPage),(NetworkTab,NetworkPage)};
        foreach(var (tab,page) in sections){
            tab.Checked+=(_,_)=>{
                foreach(var (_,other) in sections)
                    other.Visibility=page==other?Visibility.Visible:Visibility.Collapsed;
                if(SettingsNav.IsKeyboardFocusWithin)tab.Focus();
                SettingsScroll.ScrollToHome();
            };
        }
    }
}
