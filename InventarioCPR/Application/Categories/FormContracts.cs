using InventarioCPR.Infrastructure.Persistence.Models;
namespace InventarioCPR.Application.Categories;

public static class FormKinds
{
    public const string Simple="Simple",Group="Group",Brand="Brand",Model="Model",Serial="Serial",Processor="Processor",Ram="Ram",Storage="Storage",OperatingSystem="OperatingSystem";
    public static readonly string[] BuiltIns=[Brand,Model,Serial,Processor,Ram,Storage,OperatingSystem];
    public static readonly string[] All=[Simple,Group,Brand,Model,Serial,Processor,Ram,Storage,OperatingSystem];
    public static string Label(string kind)=>kind switch{Brand=>"Marca",Model=>"Modelo",Serial=>"Número de serie",Processor=>"Procesador",Ram=>"Memoria RAM y módulos",Storage=>"Almacenamiento y discos",OperatingSystem=>"Sistema operativo",Group=>"Grupo de características",_=>"Característica simple"};
}
public sealed class FormSpecification
{
    public string Kind { get; set; } = FormKinds.Simple;
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public TechnicalValueKind ValueKind { get; set; }
    public string? Help { get; set; }
    public string? Unit { get; set; }
    public bool Required { get; set; }
    public bool Active { get; set; } = true;
    public int Order { get; set; }
    public decimal? Minimum { get; set; }
    public decimal? Maximum { get; set; }
    public int? MaxLength { get; set; }
    public bool Repeatable { get; set; }
    public int MinItems { get; set; }
    public int MaxItems { get; set; } = 25;
    public List<OptionEdit> Options { get; set; } = [];
    public List<FormSpecification> Children { get; set; } = [];
}
public sealed record LibraryEdit(Guid RequestId,Guid IdentityId,int ExpectedRevision,string Code,string Name,FormSpecification Specification,bool IsActive=true);
public sealed record LibraryItem(Guid IdentityId,int Revision,string Code,string Name,bool IsActive,FormSpecification Specification,IReadOnlyList<string>? UsedBy=null);
public sealed class CharacteristicGroupInput
{
    public string Key { get; set; } = "";
    public List<CharacteristicGroupOccurrence> Rows { get; set; } = [];
}
public sealed class CharacteristicGroupOccurrence
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public List<CharacteristicInput> Values { get; set; } = [];
}
