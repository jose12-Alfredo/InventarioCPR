namespace InventarioCPR.Application.Categories;

public sealed record CategoryIcon(string Key, string Name, params string[] Synonyms);

public static class CategoryIcons
{
    public static readonly IReadOnlyList<CategoryIcon> Catalog =
    [
        new("inventory", "Activo", "inventario", "paquete"),
        new("folder", "Carpeta", "categoría"),
        new("laptop", "Portátil", "laptop", "notebook"),
        new("desktop", "Computadora de escritorio", "pc", "computador de escritorio"),
        new("monitor", "Monitor", "pantalla"),
        new("device", "Teléfono móvil", "celular", "smartphone"),
        new("peripheral", "Teclado", "periférico"),
        new("disk", "Almacenamiento", "disco", "ssd"),
        new("camera", "Cámara", "fotografía"),
        new("recording", "Audio y grabación", "micrófono", "sonido"),
        new("chair", "Silla", "sillón", "butaca"),
        new("desk", "Escritorio", "mesa"),
        new("cleaning", "Limpieza", "aseo", "escoba"),
        new("iron", "Plancha de ropa", "plancha", "planchado"),
        new("vacuum", "Aspiradora", "aspirador"),
        new("wrench", "Herramientas", "mantenimiento"),
        new("layers", "Capas", "materiales")
    ];

    public static string Resolve(CategoryItem? item) =>
        item is not null && item.Icon != "inventory" && Catalog.Any(x => x.Key == item.Icon)
            ? item.Icon : item?.IsGroup == true ? "folder" : "inventory";

    public static string Suggest(string name) => Catalog.FirstOrDefault(icon =>
        icon.Synonyms.Prepend(icon.Name).Any(word => word.Length <= 2
            ? name.Split(' ').Contains(word, StringComparer.OrdinalIgnoreCase)
            : CategoryPickerTree.Matches(name, word)))?.Key ?? "inventory";
}
