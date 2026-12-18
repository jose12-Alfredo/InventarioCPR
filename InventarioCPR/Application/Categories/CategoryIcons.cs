using System.Globalization;
using System.Text.RegularExpressions;

namespace InventarioCPR.Application.Categories;

public sealed record CategoryIcon(string Key, string Group, string Name, params string[] Synonyms)
{
    public IEnumerable<string> Terms => Synonyms.Prepend(Name);
}

public static class CategoryIcons
{
    public static readonly IReadOnlyList<CategoryIcon> Catalog =
    [
        new("inventory", "Generales", "Activo", "inventario", "paquete"),
        new("folder", "Generales", "Carpeta", "categoría"),
        new("layers", "Generales", "Capas", "materiales"),
        new("briefcase-business", "Generales", "Oficina", "maletín"),

        new("laptop", "Computación", "Portátil", "laptop", "notebook", "portátiles"),
        new("monitor", "Computación", "Monitor", "pantalla", "monitores"),
        new("desktop", "Computación", "Computadora de escritorio", "pc", "computador de escritorio", "computadoras de escritorio", "computación", "informática"),
        new("printer", "Computación", "Impresora", "impresión", "fotocopiadora", "multifuncional"),
        new("peripheral", "Computación", "Teclado", "periférico"),
        new("mouse", "Computación", "Ratón", "mouse", "ratones"),
        new("disk", "Computación", "Almacenamiento", "disco", "ssd"),
        new("router", "Computación", "Router", "redes", "wifi", "enrutador"),
        new("server", "Computación", "Servidor", "servidores"),
        new("device", "Computación", "Teléfono móvil", "celular", "celulares", "smartphone", "teléfono"),
        new("tablet", "Computación", "Tableta", "tablet"),

        new("cleaning", "Limpieza", "Limpieza", "aseo", "escoba"),
        new("iron", "Limpieza", "Plancha de ropa", "plancha", "planchado"),
        new("vacuum", "Limpieza", "Aspiradora", "aspirador"),
        new("washing-machine", "Limpieza", "Lavadora", "lavarropas", "lavandería"),

        new("chair", "Muebles", "Silla", "butaca"),
        new("desk", "Muebles", "Escritorio"),
        new("work-table", "Muebles", "Mesa"),
        new("armchair", "Muebles", "Sillón", "sillones", "muebles", "mobiliario"),
        new("sofa", "Muebles", "Sofá", "sofás"),
        new("lamp-desk", "Muebles", "Lámpara", "iluminación", "flexo"),

        new("car", "Vehículos", "Automóvil", "auto", "carro", "coche", "automóviles", "vehículo"),
        new("motorbike", "Vehículos", "Motocicleta", "moto"),
        new("pickup", "Vehículos", "Camioneta", "pickup", "pick up"),
        new("truck", "Vehículos", "Camión", "camiones"),
        new("van", "Vehículos", "Furgoneta", "minibús", "furgón"),

        new("camera", "Audiovisual", "Cámara", "fotografía"),
        new("mic", "Audiovisual", "Micrófono", "mic"),
        new("projector", "Audiovisual", "Proyector", "proyectores", "data show"),
        new("recording", "Audiovisual", "Audio y grabación", "sonido", "audio", "grabación"),
        new("clapperboard", "Audiovisual", "Producción audiovisual", "audiovisual", "audiovisuales", "cine", "video"),
        new("speaker", "Audiovisual", "Parlante", "altavoz", "bocina"),
        new("headphones", "Audiovisual", "Auriculares", "audífonos", "cascos"),

        new("wrench", "Herramientas", "Herramientas", "herramienta", "llave", "mantenimiento"),
        new("drill", "Herramientas", "Taladro", "perforadora"),
        new("hammer", "Herramientas", "Martillo", "mazo"),
        new("screwdriver", "Herramientas", "Destornillador", "desarmador", "destornilladores"),

        new("snowflake", "Climatización", "Climatización", "refrigeración", "frío"),
        new("air-vent", "Climatización", "Aire acondicionado", "aires acondicionados", "split", "acondicionador"),
        new("fan", "Climatización", "Ventilador", "ventiladores", "ventilación", "abanico")
    ];

    public static string Resolve(CategoryItem? item) =>
        item is not null && item.Icon != "inventory" && Catalog.Any(x => x.Key == item.Icon)
            ? item.Icon : item?.IsGroup == true ? "folder" : "inventory";

    public static IEnumerable<CategoryIcon> Search(string query) => Catalog.Where(icon =>
        CategoryPickerTree.Matches(icon.Group, query) ||
        icon.Terms.Any(term => CategoryPickerTree.Matches(term, query) || CategoryPickerTree.Matches(term + "s", query)));

    // Match whole words so "PC" never matches "recepción", and prefer the most
    // specific phrase when "escritorio" also appears in a computer's name.
    public static string Suggest(string name)
    {
        var words = " " + Regex.Replace(name, @"[^\p{L}\p{N}]+", " ") + " ";
        return Catalog.SelectMany(icon => icon.Terms.Select(term => (icon.Key, term)))
            .Where(x => Contains(words, x.term) || Contains(words, x.term + "s"))
            .OrderByDescending(x => x.term.Length)
            .Select(x => x.Key).FirstOrDefault() ?? "inventory";
    }

    private static bool Contains(string text, string phrase) =>
        CultureInfo.GetCultureInfo("es-ES").CompareInfo.IndexOf(text, $" {phrase} ",
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
