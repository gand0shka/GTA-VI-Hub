// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace Launch;

public partial class Main
{
    TaskCompletionSource<bool>? pendingDialog;
    UIElement? restoreFocus;

    void InitDialogs()
    {
        DialogCancel.Click+=(_,_)=>FinishDialog(false);
        DialogAccept.Click+=(_,_)=>FinishDialog(true);
        PreviewKeyDown+=(_,e)=>{
            if(pendingDialog==null)return;
            if(e.Key==Key.Escape){e.Handled=true;FinishDialog(false);}
            else if(e.Key is Key.Left or Key.Right){
                e.Handled=true;
                if(e.Key==Key.Left && DialogCancel.IsVisible)DialogCancel.Focus();
                else DialogAccept.Focus();
            }
        };
    }

    Task<bool> Prompt(string title,string message,string? action=null,Entry? entry=null,bool restore=false,string? cancelLabel=null)
    {
        if(pendingDialog!=null)return Task.FromResult(false);
        var completion=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        pendingDialog=completion;
        restoreFocus=Keyboard.FocusedElement as UIElement;
        DialogHeading.Text=title;
        DialogSubject.Text=entry?.Label??"";
        DialogLogo.Source=entry?.Icon;
        DialogDisplay.Visibility=entry==null?Visibility.Collapsed:Visibility.Visible;
        RestoreLocal.Visibility=restore?Visibility.Visible:Visibility.Collapsed;
        RestoreLocal.IsChecked=false;
        DialogMessage.Text=message;
        DialogCancel.Content=cancelLabel??L.T("Отмена","Cancel");
        DialogCancel.Visibility=action==null?Visibility.Collapsed:Visibility.Visible;
        DialogAccept.Content=action??L.T("Закрыть","Close");
        HubBody.IsEnabled=false;
        DialogLayer.Visibility=Visibility.Visible;
        DialogScroll.ScrollToHome();
        if(SystemParameters.ClientAreaAnimation)
            DialogLayer.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(130)){FillBehavior=FillBehavior.Stop});
        (action==null?DialogAccept:DialogCancel).Focus();
        return completion.Task;
    }

    void FinishDialog(bool accepted)
    {
        if(pendingDialog is not {} completion)return;
        pendingDialog=null;
        DialogLayer.Visibility=Visibility.Collapsed;
        HubBody.IsEnabled=true;
        if(restoreFocus is {IsVisible:true,IsEnabled:true})restoreFocus.Focus();
        restoreFocus=null;
        completion.TrySetResult(accepted);
    }
}
