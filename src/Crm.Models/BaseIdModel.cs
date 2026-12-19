using System.ComponentModel.DataAnnotations;

namespace Crm.Models;

/// <summary>Base di tutti i modelli. I campi di audit non vanno inviati al modello linguistico.</summary>
public class BaseIdModel
{
    [Key] public int Id { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}
