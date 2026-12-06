using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;

namespace FT891Control;

// One protocol profile per radio model. Never assume that CAT opcodes are interchangeable.
internal interface IRadioProfile074
{
    string ModelId { get; }
    string DisplayName { get; }
    string IdCode { get; }
    RadioSpec Spec { get; }
    IReadOnlyCollection<Field> Commands { get; }
    StopBits StopBits { get; }
    Parity Parity { get; }
    Handshake HandshakeFor(bool useRts);
}

// Les trois postes partagent la même liaison série (8 bits, sans parité, 2 bits d'arrêt, RTS/CTS optionnel) ;
// les manuels FT-991A et FTDX3000 ne précisent pas d'autre réglage. Seul le catalogue de commandes change.
internal sealed class YaesuProfile074 : IRadioProfile074
{
    private readonly Field[] commands;
    public YaesuProfile074(RadioSpec spec){Spec=spec;commands=spec.AllFields.ToArray();}
    public RadioSpec Spec { get; }
    public string ModelId => Spec.Id;
    public string DisplayName => Spec.DisplayName;
    public string IdCode => Spec.IdCode;
    public IReadOnlyCollection<Field> Commands => commands;
    public StopBits StopBits => StopBits.Two;
    public Parity Parity => Parity.None;
    public Handshake HandshakeFor(bool useRts) => useRts ? Handshake.RequestToSend : Handshake.None;
}

internal static class RadioProfiles074
{
    private static readonly IReadOnlyDictionary<string,IRadioProfile074> Models =
        RadioSpecs090.All.ToDictionary(s=>s.Id,s=>(IRadioProfile074)new YaesuProfile074(s),StringComparer.OrdinalIgnoreCase);
    public static IRadioProfile074 Get(string? id)
    {
        if(id is null || !Models.TryGetValue(id,out var profile))
            throw new NotSupportedException($"Modèle radio non pris en charge : {id ?? "(aucun)"}.");
        return profile;
    }
}
