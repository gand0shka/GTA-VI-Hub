// GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
// GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Launch;

public partial class Main
{
    // Release notes are untrusted text. Render only ordinary text runs, never
    // external images, browser controls, executable links or downloaded XAML.
    static readonly Regex NoteSpan=new(@"\*\*(?<bold>[^*\n]+)\*\*|" + "\x60(?<code>[^\x60\\n]+)\x60" +
        @"|!?\[(?<title>[^\]\n]+)\]\((?<url>https?://[^\s)]+)\)",RegexOptions.NonBacktracking);
    static readonly Regex NoteTitle=new(@"^#{1,6}\s+(.+)$",RegexOptions.NonBacktracking);
    static readonly Regex NoteBullet=new(@"^[-*+]\s+",RegexOptions.NonBacktracking);

    void RenderNotes(string value)
    {
        var doc=new FlowDocument { PagePadding=new Thickness(14,10,14,14),TextAlignment=TextAlignment.Left,
            FontFamily=FontFamily,FontSize=16,LineHeight=23,IsHyphenationEnabled=false };
        var muted=(Brush)Resources["Muted"];
        var accent=(Brush)Resources["Accent"];
        bool code=false,gap=false;
        using var reader=new System.IO.StringReader(value);
        int lines=0;
        while(reader.ReadLine() is string line){
            if(++lines>1200){
                doc.Blocks.Add(new Paragraph(new Run(line+"\n"+reader.ReadToEnd())));
                break;
            }
            var text=code?line:line.Trim();
            if(text.TrimStart().StartsWith("\x60\x60\x60",StringComparison.Ordinal)){code=!code;continue;}
            if(text.Length==0){gap=true;continue;}
            var heading=NoteTitle.Match(text);
            bool title=!code&&(heading.Success||text is "Новое" or "Исправления"||
                text.Length<90 && text.StartsWith("**") && text.EndsWith("**") && text.IndexOf("**",2)==text.Length-2);
            if(heading.Success&&!code)text=heading.Groups[1].Value;
            if(!code&&NoteBullet.IsMatch(text))text=NoteBullet.Replace(text,"•  ",1);
            var p=new Paragraph { Margin=new Thickness(0,doc.Blocks.Count==0?0:gap||title?12:3,0,0) };
            gap=false;
            if(title){p.FontWeight=FontWeights.Medium;p.FontSize=19;p.Foreground=accent;}
            if(code){
                p.Inlines.Add(new Run(text){FontFamily=new FontFamily("Cascadia Mono, Consolas"),FontSize=14,Foreground=muted});
            }else{
                int start=0;
                foreach(Match token in NoteSpan.Matches(text)){
                    if(token.Index>start)p.Inlines.Add(new Run(text[start..token.Index]));
                    if(token.Groups["bold"].Success)p.Inlines.Add(new Run(token.Groups["bold"].Value){FontWeight=FontWeights.SemiBold});
                    else if(token.Groups["code"].Success)
                        p.Inlines.Add(new Run(token.Groups["code"].Value){FontFamily=new FontFamily("Cascadia Mono, Consolas"),FontSize=14,Foreground=accent});
                    else{
                        p.Inlines.Add(new Run(token.Groups["title"].Value));
                        p.Inlines.Add(new Run("  "+token.Groups["url"].Value){Foreground=muted,FontSize=14});
                    }
                    start=token.Index+token.Length;
                }
                if(start<text.Length)p.Inlines.Add(new Run(text[start..]));
            }
            doc.Blocks.Add(p);
        }
        NotesText.Document=doc;
        NotesText.ScrollToHome();
        foreach(var button in new[]{Russian,Original,Translate}){
            bool active=button==(value==source?Original:value==summary?Russian:Translate);
            button.SetResourceReference(Control.BackgroundProperty,active?"Accent":"KeyFace");
            button.SetResourceReference(Control.ForegroundProperty,active?"Ink":"TextColor");
        }
    }
}
