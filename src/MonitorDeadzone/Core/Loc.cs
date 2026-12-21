using System.Collections.Generic;
using System.ComponentModel;

namespace MonitorDeadzone.Core;

/// <summary>UI strings in Portuguese and English; XAML binds to the indexer and refreshes on language change.</summary>
public sealed class Loc : INotifyPropertyChanged
{
    public static Loc Instance { get; } = new();

    private string _language = "pt";

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Language
    {
        get => _language;
        set
        {
            _language = value == "en" ? "en" : "pt";
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        }
    }

    public string this[string key] =>
        (_language == "en" ? En : Pt).TryGetValue(key, out var text) ? text : key;

    public string Format(string key, params object[] args) => string.Format(this[key], args);

    internal static readonly Dictionary<string, string> Pt = new()
    {
        ["AppTitle"] = "Zona morta do monitor",
        ["Subtitle"] = "Monitor principal · {0} × {1} nativo",
        ["Usable"] = "{0} px úteis",
        ["SideLabel"] = "Faixa preta em cada lado",
        ["Px"] = "px",
        ["StatusApplied"] = "Em uso: {0} px por lado · área útil {1} × {2}",
        ["StatusFull"] = "Em uso: tela inteira, sem faixas",
        ["StatusPending"] = "Clique em Aplicar para usar {0} px por lado",
        ["StatusBusy"] = "Aplicando… a tela vai piscar",
        ["Apply"] = "Aplicar",
        ["Full"] = "Tela inteira",
        ["Find"] = "Encontrar a linha morta",
        ["Options"] = "Opções",
        ["StartWithWindows"] = "Abrir com o Windows, na bandeja",
        ["AutoReapply"] = "Reaplicar se o Windows ou o driver desfizer",
        ["Language"] = "Idioma",
        ["TrayOpen"] = "Abrir",
        ["TrayApply"] = "Aplicar {0} px por lado",
        ["TrayExit"] = "Sair",
        ["TrayTip"] = "Zona morta: {0} px por lado",
        ["TrayTipOff"] = "Zona morta: desligada",
        ["StillRunning"] = "Continua rodando aqui na bandeja.",
        ["Error"] = "Não deu para mudar a tela: {0}",
        ["NoNvidia"] = "Precisa de uma placa NVIDIA com o driver instalado.",
        ["PatternHelp"] = "Clique logo depois da linha morta, em cada lado.   Espaço ou botão direito: troca a cor.   Enter: usar.   Esc: cancelar.",
        ["PatternPick"] = "Esquerda: {0} · Direita: {1}  →  {2} px por lado",
        ["PatternHover"] = "{0} px da borda",
        ["NotSet"] = "—",
    };

    internal static readonly Dictionary<string, string> En = new()
    {
        ["AppTitle"] = "Monitor dead zone",
        ["Subtitle"] = "Main display · {0} × {1} native",
        ["Usable"] = "{0} px usable",
        ["SideLabel"] = "Black bar on each side",
        ["Px"] = "px",
        ["StatusApplied"] = "In use: {0} px per side · usable area {1} × {2}",
        ["StatusFull"] = "In use: full screen, no bars",
        ["StatusPending"] = "Click Apply to use {0} px per side",
        ["StatusBusy"] = "Applying… the screen will blink",
        ["Apply"] = "Apply",
        ["Full"] = "Full screen",
        ["Find"] = "Find the dead line",
        ["Options"] = "Options",
        ["StartWithWindows"] = "Start with Windows, in the tray",
        ["AutoReapply"] = "Reapply if Windows or the driver undoes it",
        ["Language"] = "Language",
        ["TrayOpen"] = "Open",
        ["TrayApply"] = "Apply {0} px per side",
        ["TrayExit"] = "Exit",
        ["TrayTip"] = "Dead zone: {0} px per side",
        ["TrayTipOff"] = "Dead zone: off",
        ["StillRunning"] = "Still running here in the tray.",
        ["Error"] = "Could not change the display: {0}",
        ["NoNvidia"] = "Needs an NVIDIA GPU with its driver installed.",
        ["PatternHelp"] = "Click just past the dead line on each side.   Space or right click: change colour.   Enter: use it.   Esc: cancel.",
        ["PatternPick"] = "Left: {0} · Right: {1}  →  {2} px per side",
        ["PatternHover"] = "{0} px from the edge",
        ["NotSet"] = "—",
    };
}
