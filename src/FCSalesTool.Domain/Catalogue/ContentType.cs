namespace FCSalesTool.Domain.Catalogue;

/// <summary>What a <see cref="ProductContent"/> is, and so what its quantity counts.</summary>
public enum ContentType
{
    /// <summary>Days of Omega time.</summary>
    OmegaDays,

    /// <summary>PLEX.</summary>
    Plex,

    /// <summary>Skill points.</summary>
    SkillPoints,

    /// <summary>Multiple Character Training certificates.</summary>
    Mct,

    /// <summary>Skill extractors.</summary>
    SkillExtractor,

    /// <summary>Cerebral accelerators.</summary>
    Accelerator,

    /// <summary>Skins, apparel and other cosmetic items.</summary>
    Cosmetic,

    /// <summary>Anything else.</summary>
    Other,
}
