using System.Net;
using System.Text;
using Notchwick.Core.Themes;

namespace Notchwick.Core.Drawer;

/// <summary>The theme chosen in Notchwick and the Windows accent colour fitted to it: the page looks like the notch.</summary>
public sealed record PageLook(ThemePalette Theme, AccentShades Accent);

/// <summary>The page the phone opens: the files, each with a download, and all of them as one archive.</summary>
public static class PhonePage
{
    /// <summary>
    /// The typeface of the README's cover, for the name at the top. Inside the page, as the phone may have no internet.
    /// Reduced to a few letters: other texts need the phone's own typeface.
    /// </summary>
    private static readonly string Font = ReadFont();

    private static string ReadFont()
    {
        using var stream = typeof(PhonePage).Assembly.GetManifestResourceStream("Boldonse.woff2")!;
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return Convert.ToBase64String(bytes.ToArray());
    }

    /// <param name="nonce">Allows only this page's own style and script (see the server's content policy).</param>
    public static string Render(IReadOnlyList<DrawerItem> items, PageLook look, string nonce)
    {
        var theme = look.Theme;
        var rows = new StringBuilder();
        for (var i = 0; i < items.Count; i++)
        {
            rows.Append($"""
                <li><a href="f/{i}" download><span class="t"><b>{Text(items[i].Name)}</b><small data-i="{i}">{FileSizeText.Format(items[i].Size)}</small></span>
                <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 4v11M7.5 11 12 15.5 16.5 11M5 20h14"/></svg></a></li>

                """);
        }
        var all = items.Count == 1
            ? """<a class="all" href="f/0" download>İndir</a>"""
            : """<a class="all" href="all.zip" download>Tümünü indir (zip)</a>""";
        return $$$"""
            <!DOCTYPE html>
            <html lang="tr"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover">
            <meta name="theme-color" content="{{{theme.Background}}}">
            <meta name="robots" content="noindex"><title>Notchwick</title>
            <style nonce="{{{nonce}}}">
            @font-face{font-family:Boldonse;src:url(data:font/woff2;base64,{{{Font}}}) format("woff2")}
            :root{color-scheme:{{{(theme.IsLight ? "light" : "dark")}}};--bg:{{{theme.Background}}};--card:{{{theme.Tile}}};--ink:{{{theme.Text}}};--soft:{{{theme.SubText}}};--ac:{{{look.Accent.Color}}};--on:{{{look.Accent.On}}}}
            *{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:17px/1.4 -apple-system,system-ui,Roboto,sans-serif}
            main{max-width:560px;margin:auto;padding:28px 18px calc(110px + env(safe-area-inset-bottom))}
            h1{font:400 34px/1.5 Boldonse,system-ui,sans-serif;margin:0}p{margin:4px 0 20px;color:var(--soft)}
            ul{list-style:none;margin:0;padding:0}li a{display:flex;align-items:center;gap:14px;min-height:64px;margin-bottom:8px;padding:10px 16px;border-radius:18px;background:var(--card);color:inherit;text-decoration:none}
            .t{flex:1;min-width:0}b{display:block;font-weight:600;overflow-wrap:anywhere}small{font-size:15px;color:var(--soft)}
            svg{flex:none;width:26px;height:26px;fill:none;stroke:var(--ac);stroke-width:1.7;stroke-linecap:round;stroke-linejoin:round}
            footer{position:fixed;inset:auto 0 0;padding:12px 18px calc(16px + env(safe-area-inset-bottom));background:var(--bg)}
            .all{display:grid;place-items:center;max-width:524px;min-height:52px;margin:auto;border-radius:26px;background:var(--ac);color:var(--on);font-weight:600;text-decoration:none}
            a:active{opacity:.7}.over a{pointer-events:none;opacity:.5}
            </style></head><body><main><h1>Notchwick</h1>
            <p id="s" role="status">{{{items.Count}}} dosya · {{{FileSizeText.Format(items.Sum(i => i.Size))}}}</p>
            <ul>
            {{{rows}}}</ul></main><footer>{{{all}}}</footer>
            <script nonce="{{{nonce}}}">{
            const s=document.getElementById('s'),cells=[...document.querySelectorAll('[data-i]')],size=cells.map(c=>c.textContent);let missed=0;
            const end=t=>{s.textContent=t;document.body.className='over'};
            const ask=async()=>{try{
              const r=await fetch('s',{cache:'no-store'});if(!r.ok)throw 0;const d=await r.json();missed=0;
              d.files.forEach((p,i)=>cells[i].textContent=p>=100?'Gönderildi':p>0?'%'+p:size[i]);
              if(d.done)return end('Hepsi gönderildi. Dosyalar İndirilenler klasöründe.');
            }catch{if(++missed>2)return end('Paylaşım kapandı. Yeniden göndermek için bilgisayardaki QR kodu okutun.')}
            setTimeout(ask,1000)};ask()}</script></body></html>
            """;
    }

    private static string Text(string s) => WebUtility.HtmlEncode(s);
}
