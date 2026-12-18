// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Launch;

public partial class Main
{
    [StructLayout(LayoutKind.Sequential)]
    struct PropertyKey
    {
        public Guid Category;
        public uint Id;
    }
    [StructLayout(LayoutKind.Explicit,Size=24)]
    struct Variant
    {
        [FieldOffset(0)] public ushort Type;
        [FieldOffset(8)] public IntPtr Value;
    }
    [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore
    {
        void GetCount(out uint count);
        void GetAt(uint index,out PropertyKey key);
        void GetValue(ref PropertyKey key,out Variant value);
        void SetValue(ref PropertyKey key,ref Variant value);
        void Commit();
    }
    [DllImport("shell32.dll")]
    static extern int SHGetPropertyStoreForWindow(IntPtr hwnd,ref Guid iid,out IPropertyStore store);

    [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
    static extern void SHChangeNotify(int change,uint flags,string item,IntPtr other);

    void SyncDesktopIcon()
    {
        var desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if(string.IsNullOrEmpty(desktop))return;
        var path=Path.Combine(desktop,"GTA VI Hub.lnk");
        var icon=Path.Combine(Port.Folder,$"HubTheme{preferences.Theme}.ico");
        if(!File.Exists(path) || !File.Exists(icon))return;
        try {
            dynamic link=shell.CreateShortcut(path);
            if(!string.Equals((string)link.TargetPath,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase))return;
            if(string.Equals(((string)link.IconLocation).Replace(", ",","),icon+",0",StringComparison.OrdinalIgnoreCase))return;
            link.IconLocation=icon+",0";
            link.Save();
            SHChangeNotify(0x2000,0x0005,path,IntPtr.Zero);
        } catch(Exception e) when(e is IOException or UnauthorizedAccessException or COMException){
            Info.Text=L.T("Не удалось обновить значок ярлыка на рабочем столе","Could not update desktop shortcut icon");
        }
    }

    void SetTaskbarTheme(int theme)
    {
        var hwnd=new WindowInteropHelper(this).Handle;
        var path=Path.Combine(Port.Folder,$"HubTheme{theme}.ico");
        if(hwnd==IntPtr.Zero || !File.Exists(path))return;
        var iid=typeof(IPropertyStore).GUID;
        if(SHGetPropertyStoreForWindow(hwnd,ref iid,out var store)<0)return;
        try {
            void Write(uint id,string text){
                var key=new PropertyKey{Category=new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),Id=id};
                var data=new Variant{Type=31,Value=Marshal.StringToCoTaskMemUni(text)};
                try{store.SetValue(ref key,ref data);}
                finally{Marshal.FreeCoTaskMem(data.Value);}
            }
            Write(2,"\""+Environment.ProcessPath+"\"");
            Write(4,"GTA VI Hub");
            Write(3,path+",0");
            Write(5,"GTAVI.Hub.Radio.Theme"+theme);
            store.Commit();
        }catch(COMException ex){System.Diagnostics.Debug.WriteLine(ex);}
        finally{Marshal.ReleaseComObject(store);}
    }
}
