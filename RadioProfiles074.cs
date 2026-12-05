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
    IReadOnlyCollection<Field> Commands { get; }
    StopBits StopBits { get; }
    Parity Parity { get; }
    Handshake HandshakeFor(bool useRts);
}

internal sealed class Ft891Profile074 : IRadioProfile074
{
    public string ModelId => "FT-891";
    public string DisplayName => "YAESU FT-891";
    public IReadOnlyCollection<Field> Commands => Catalog.All.ToArray();
    public StopBits StopBits => StopBits.Two;
    public Parity Parity => Parity.None;
    public Handshake HandshakeFor(bool useRts) => useRts ? Handshake.RequestToSend : Handshake.None;
}

internal static class RadioProfiles074
{
    private static readonly IReadOnlyDictionary<string,IRadioProfile074> Models =
        new Dictionary<string,IRadioProfile074>(StringComparer.OrdinalIgnoreCase)
        { ["FT-891"] = new Ft891Profile074() };
    public static IRadioProfile074 Get(string? id)
    {
        if(id is null || !Models.TryGetValue(id,out var profile))
            throw new NotSupportedException($"Modèle radio non pris en charge : {id ?? "(aucun)"}.");
        return profile;
    }
}
