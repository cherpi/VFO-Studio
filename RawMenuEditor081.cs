using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
namespace VFOStudio;
public partial class MainWindow
{
    // All menu 05 entries are eligible. Reset and firmware remain protected.
    // Non-numeric menus are read-only until a model-specific validator is provided.
    private static bool IsSafeRawWrite081(string id)=>IsReadableMenu(id)&&id.Length==4&&
        id.All(char.IsAsciiDigit)&&id[..2] is not ("17" or "18");
    private bool CanEditRaw081(string id,string value)=>IsSafeRawWrite081(id)&&
        rawMenus.TryGetValue(id,out var cell)&&cell.Text.Length>0&&
        cell.Text.Length<=12&&cell.Text.All(c=>char.IsAsciiLetterOrDigit(c))&&
        (id is "0506" or "0507" or "0508" ? value.Length is >=1 and <=12 : value.Length==cell.Text.Length)&&value.All(c=>char.IsAsciiLetterOrDigit(c)||c is '+' or '-')&&value!=cell.Text&&ValidMenuChoice083(id,value);
    private async Task ApplyRawMenu081(string id,string proposed)
    {
        if(!CanEditRaw081(id,proposed))return;
        string before=rawMenus[id].Text;
        string warning=id is "0506" or "0507" or "0508"
            ? "\n\nATTENTION : ce réglage CAT peut interrompre la connexion USB.\nAprès validation, adapte les paramètres de Connexion USB avant de reconnecter."
            : "";
        if(!Confirm($"Menu {id.Insert(2,"-")}\nValeur actuelle : {before}\nNouvelle valeur brute : {proposed}{warning}\n\nConfirmer l'écriture sur le FT-891 ?"))return;
        await Work(async(link,log)=>
        {
            if(link.IsDemo)return;
            // Recheck the current value to avoid overwriting a change made on the transceiver.
            string current=await Task.Run(()=>link.ReadMenu(id,log));
            if(current!=before)throw new InvalidOperationException("Valeur modifiée sur le poste. Recharge les paramètres avant d'écrire.");
            string actual;
            try{actual=await Task.Run(()=>link.WriteMenu081(id,proposed,log));}
            catch(Exception ex) when(id is "0506" or "0507" or "0508")
            {
                // The radio may switch its CAT settings before the read-back succeeds.
                Feedback.Text="Liaison CAT potentiellement modifiée. Reconnecte avec les nouveaux réglages. " + ex.Message;
                log(Feedback.Text);
                return;
            }
            rawMenus[id].Text=actual;
            SetTip092(rawMenus[id],"Relu après écriture : {0}",actual);
            if(rawEditors081.TryGetValue(id,out var editor))
            {editor.Input.Text=actual;editor.Apply.IsEnabled=false;}
            Feedback.Text=$"Menu {id.Insert(2,"-")} : valeur confirmée {actual}.";
        });
    }
}
