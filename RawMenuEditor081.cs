using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
namespace FT891Control;
public partial class MainWindow
{
    // 05 CAT communication, 17 reset, 18 firmware are deliberately protected.
    // Non-numeric menus are read-only until a model-specific validator is provided.
    private static bool IsSafeRawWrite081(string id)=>IsReadableMenu(id)&&id.Length==4&&
        id.All(char.IsAsciiDigit)&&id[..2] is not ("05" or "17" or "18");
    private bool CanEditRaw081(string id,string value)=>IsSafeRawWrite081(id)&&
        rawMenus.TryGetValue(id,out var cell)&&cell.Text.Length>0&&
        cell.Text.Length<=12&&cell.Text.All(char.IsAsciiDigit)&&
        value.Length==cell.Text.Length&&value.All(char.IsAsciiDigit)&&value!=cell.Text;
    private async Task ApplyRawMenu081(string id,string proposed)
    {
        if(!CanEditRaw081(id,proposed))return;
        string before=rawMenus[id].Text;
        if(!Confirm($"Menu {id.Insert(2,"-")}\nValeur actuelle : {before}\nNouvelle valeur brute : {proposed}\n\nConfirmer l'écriture sur le FT-891 ?"))return;
        await Work(async(link,log)=>
        {
            if(link.IsDemo)return;
            // Recheck the current value to avoid overwriting a change made on the transceiver.
            string current=await Task.Run(()=>link.ReadMenu(id,log));
            if(current!=before)throw new InvalidOperationException("Valeur modifiée sur le poste. Recharge les paramètres avant d'écrire.");
            string actual=await Task.Run(()=>link.WriteMenu081(id,proposed,log));
            rawMenus[id].Text=actual;
            rawMenus[id].ToolTip="Relu après écriture : "+actual;
            if(rawEditors081.TryGetValue(id,out var editor))
            {editor.Input.Text=actual;editor.Apply.IsEnabled=false;}
            Feedback.Text=$"Menu {id.Insert(2,"-")} : valeur confirmée {actual}.";
        });
    }
}
