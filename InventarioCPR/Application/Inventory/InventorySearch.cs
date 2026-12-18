using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using InventarioCPR.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InventarioCPR.Application.Inventory;

public sealed partial class InventoryService
{
    // One row per searchable value. Keep the definition key across revisions, but only use
    // the latest asset snapshot. Never join a previous custody, classification or inspection.
    private const string Cells = """
        WITH assets AS MATERIALIZED (
            SELECT e.*, CASE WHEN e."DraftPayload" IS JSON OBJECT THEN e."DraftPayload"::jsonb END AS draft
            FROM equipment e WHERE @all OR e."Id" = ANY(@ids)
        ), definitions AS (
            SELECT DISTINCT ON ("CategoryId","Key") * FROM category_attribute_definitions
            ORDER BY "CategoryId","Key","Revision" DESC
        ), current_values AS (
            SELECT a."Id" AS id, a."CategoryId" AS cat, old."Key" AS key,
                coalesce(v."TextValue",v."IntegerValue"::text,trim_scale(v."DecimalValue")::text,
                    v."DateValue"::text,CASE v."BooleanValue" WHEN true THEN 'Sí' WHEN false THEN 'No' END,o."Label") AS val,
                o."Key" AS choice
            FROM assets a
            JOIN LATERAL (SELECT * FROM asset_characteristic_revisions r WHERE r."EquipmentId"=a."Id"
                ORDER BY r."Revision" DESC LIMIT 1) r ON r."CategoryId"=a."CategoryId"
            JOIN asset_characteristic_values v ON v."RevisionId"=r."Id"
            JOIN category_attribute_definitions old ON old."Id"=v."DefinitionId"
            LEFT JOIN asset_characteristic_selections s ON s."ValueId"=v."Id"
            LEFT JOIN category_attribute_options o ON o."Id"=s."OptionId"
            WHERE a.draft IS NULL
            UNION ALL
            SELECT a."Id",a."CategoryId",item->>'Key',item->>'Value',opt
            FROM assets a CROSS JOIN LATERAL (
                SELECT jsonb_array_elements(a.draft->'Characteristics') AS item
                UNION ALL SELECT jsonb_path_query(a.draft,'$.CharacteristicGroups[*].Rows[*].Values[*]')
            ) items LEFT JOIN LATERAL jsonb_array_elements_text(item->'Options') opt ON true
        ), cells(id,key,label,val,unit,choice) AS (
            SELECT a."Id",f.key,f.label,f.val,f.unit,NULL::text
            FROM assets a
            JOIN equipment_categories c ON c."Id"=a."CategoryId"
            LEFT JOIN equipment_categories p ON p."Id"=c."ParentId"
            LEFT JOIN equipment_brands b ON b."Id"=a."BrandId"
            LEFT JOIN commercial_models m ON m."Id"=a."CommercialModelId"
            LEFT JOIN companies owner ON owner."Id"=a."OwnerCompanyId"
            LEFT JOIN companies usr ON usr."Id"=a."UsingCompanyId"
            LEFT JOIN equipment_custodies ec ON ec."EquipmentId"=a."Id" AND ec."EndedAtUtc" IS NULL
            LEFT JOIN staff_members w ON w."Id"=ec."WorkerId"
            LEFT JOIN areas ar ON ar."Id"=CASE WHEN ec."Id" IS NULL THEN a."OwnerAreaId" ELSE w."AreaId" END
            LEFT JOIN LATERAL (SELECT * FROM equipment_inspections i WHERE i."EquipmentId"=a."Id"
                ORDER BY i."InspectedAtUtc" DESC,i."Id" DESC LIMIT 1) i ON true
            LEFT JOIN technical_configurations t ON t."EquipmentId"=a."Id" AND t."EffectiveToUtc" IS NULL
            CROSS JOIN LATERAL (SELECT coalesce(a.draft->>'Serial',a."SerialNumber") AS serial,
                coalesce(a.draft->>'SerialStatus',a."SerialAvailability") AS state) sn
            CROSS JOIN LATERAL (VALUES
                ('code','Código',CASE WHEN a."Code" NOT LIKE '~BORRADOR-%' THEN a."Code" END,NULL::text),
                ('name','Activo',a."Name",NULL),
                ('Brand','Marca',coalesce(a.draft->>'Brand',b."Name"),NULL),
                ('Model','Modelo',coalesce(a.draft->>'Model',m."Name"),NULL),
                ('Serial','N.º de serie',sn.serial,NULL),
                ('serialState','Estado de serie',CASE
                    WHEN sn.state IN ('not-applicable','NotApplicable') THEN 'Sin serie'
                    WHEN sn.state IN ('illegible','Illegible') THEN 'Ilegible'
                    WHEN sn.state IN ('pending','PendingVerification') OR nullif(trim(sn.serial),'') IS NULL THEN 'Pendiente'
                    ELSE 'Registrado' END,NULL),
                ('worker','Responsable',w."Name",NULL),('area','Área',ar."Name",NULL),
                ('owner','Empresa propietaria',owner."Name",NULL),('user','Empresa usuaria',usr."Name",NULL),
                ('category','Categoría',coalesce(p."Name",c."Name"),NULL),
                ('child','Subcategoría',CASE WHEN p."Id" IS NOT NULL THEN c."Name" END,NULL),
                ('physical','Condición física',coalesce(a.draft->>'PhysicalCondition',i."PhysicalCondition"),NULL),
                ('operational','Condición operativa',coalesce(a.draft->>'OperationalCondition',i."OperationalCondition"),NULL),
                ('availability','Disponibilidad',CASE WHEN a."RegistrationState"='Definitive'
                    THEN CASE WHEN ec."Id" IS NULL THEN 'Libre' ELSE 'Ocupado' END END,NULL),
                ('Processor','Procesador',concat_ws(' ',coalesce(a.draft->>'ProcessorManufacturer',t."ProcessorManufacturer"),
                    coalesce(a.draft->>'ProcessorModel',t."ProcessorModel"),coalesce(a.draft->>'ProcessorName',t."ProcessorDesignation")),NULL),
                ('OperatingSystem','Sistema operativo',coalesce(a.draft->>'OperatingSystem',t."OperatingSystem"),NULL),
                ('Ram','Memoria RAM',coalesce(a.draft->>'TotalRamGb',trim_scale(t."TotalRamGb")::text,
                    (SELECT trim_scale(sum(r."CapacityGb"))::text FROM ram_modules r WHERE r."TechnicalConfigurationId"=t."Id"),
                    (SELECT trim_scale(sum((r->>'CapacityGb')::numeric))::text FROM jsonb_array_elements(a.draft->'RamModules') r)), 'GB')
            ) f(key,label,val,unit) WHERE nullif(trim(f.val),'') IS NOT NULL
            UNION ALL
            SELECT v.id,'field:'||v.key,d."Label",
                coalesce(o."Label",CASE WHEN d."ValueKind"='Boolean' THEN CASE lower(v.val)
                    WHEN 'true' THEN 'Sí' WHEN 'false' THEN 'No' ELSE v.val END ELSE v.val END,v.choice),
                d."Unit",v.choice
            FROM current_values v JOIN definitions d ON d."CategoryId"=v.cat AND d."Key"=v.key
            LEFT JOIN category_attribute_options o ON o."DefinitionId"=d."Id" AND o."Key"=v.choice
            UNION ALL
            SELECT a."Id",'Storage','Almacenamiento',concat_ws(' ',s."Technology",s."Interface",trim_scale(s."Capacity"),s."CapacityUnit"),NULL,NULL
            FROM assets a JOIN technical_configurations t ON t."EquipmentId"=a."Id" AND t."EffectiveToUtc" IS NULL
            JOIN storage_units s ON s."TechnicalConfigurationId"=t."Id"
            UNION ALL
            SELECT a."Id",'Storage','Almacenamiento',concat_ws(' ',s->>'Technology',s->>'Interface',s->>'Capacity',s->>'Unit'),NULL,NULL
            FROM assets a CROSS JOIN LATERAL jsonb_array_elements(a.draft->'StorageUnits') s
            UNION ALL
            SELECT a."Id",'field:'||d."Key",d."Label",coalesce(v."TextValue",trim_scale(v."NumberValue")::text,
              CASE v."BooleanValue" WHEN true THEN 'Sí' WHEN false THEN 'No' END),d."Unit",NULL
            FROM assets a JOIN technical_configurations t ON t."EquipmentId"=a."Id" AND t."EffectiveToUtc" IS NULL
            JOIN technical_attribute_values v ON v."TechnicalConfigurationId"=t."Id"
            JOIN category_attribute_definitions d ON d."Id"=v."DefinitionId" AND d."CategoryId"=a."CategoryId"
        )
        """;

    private sealed record Cell(Guid Id, string Key, string Label, string Value, string? Choice);
    private sealed record Hit(Guid Id, bool Exact, string? Reason, bool Pass);
    private const string PageCells = """
        SELECT id AS "Id",key AS "Key",label AS "Label",concat_ws(' ',val,unit) AS "Value",choice AS "Choice"
        FROM cells WHERE val IS NOT NULL
        """;

    private static Task<List<Cell>> ReadCells(InventoryDbContext db, Guid[] ids, CancellationToken ct) =>
        db.Database.SqlQueryRaw<Cell>(Cells + PageCells, new NpgsqlParameter("all", false),
            new NpgsqlParameter("ids", ids)).ToListAsync(ct);

    // Match terms independently across fields. Bind a named numeric property to its own
    // value, so RAM 16 cannot be satisfied by a disk size or a digit in the serial.
    private const string Match = """
        , terms AS (SELECT unnest(@terms) term),
        fields AS MATERIALIZED (
            SELECT *,lower(translate(label,'ÁÉÍÓÚÜÑáéíóúüñ','AEIOUUNaeiouun')) name,
                lower(translate(regexp_replace(val||coalesce(unit,''),'\s+','','g'),'ÁÉÍÓÚÜÑáéíóúüñ','AEIOUUNaeiouun')) textval
            FROM cells WHERE nullif(trim(val),'') IS NOT NULL
        ), numeric_terms AS (
            SELECT term FROM terms WHERE term ~ '^[0-9]+([.,][0-9]+)?(gb|mb|tb)?$'
        ), named_numbers AS (
            SELECT term FROM terms WHERE term='ram' AND EXISTS (SELECT FROM numeric_terms)
            UNION
            SELECT word.term FROM terms word
            JOIN fields x ON (x.key='Ram' OR x.key LIKE 'field:%')
                AND x.val ~ '^[0-9]+([.,][0-9]+)?$' AND word.term=ANY(string_to_array(x.name,' '))
            WHERE length(word.term)>=2 AND word.term ~ '^[a-z]+$' AND EXISTS (SELECT FROM numeric_terms)
        ), paired AS (
            SELECT DISTINCT f.id, w.term FROM named_numbers w
            JOIN fields f ON (f.key='Ram' OR f.key LIKE 'field:%') AND w.term=ANY(string_to_array(f.name,' '))
            JOIN numeric_terms n ON strpos(f.textval,n.term)>0
        ), hits AS (
            SELECT f.id, bool_or(key IN ('Serial','code') AND textval=@exact) exact,
                string_agg(DISTINCT label||' · '||concat_ws(' ',val,unit), '  /  ') FILTER (WHERE term IS NOT NULL) reason
            FROM fields f LEFT JOIN terms ON strpos(textval,term)>0 OR
                (key LIKE 'field:%' AND strpos(name,term)>0) OR
                (key IN ('Ram','Storage','Processor','OperatingSystem') AND strpos(name,term)>0)
            GROUP BY f.id
            HAVING count(DISTINCT term)=cardinality(@terms)
        ), checks AS (
            SELECT id, count(DISTINCT n) passed FROM fields f
            JOIN jsonb_array_elements(@criteria::jsonb) WITH ORDINALITY AS q(test,n) ON f.key=test->>'Key'
            WHERE CASE
                WHEN (test->>'Choice')::boolean THEN choice=test->>'Value'
                WHEN (test->>'Numeric')::boolean THEN
                    CASE WHEN replace(val,',','.') ~ '^-?[0-9]+(\.[0-9]+)?$' THEN
                        CASE WHEN (test->>'Minimum')::boolean THEN replace(val,',','.')::numeric >= (test->>'Value')::numeric
                        ELSE replace(val,',','.')::numeric = (test->>'Value')::numeric END ELSE false END
                WHEN key='serialState' THEN val=test->>'Value'
                ELSE strpos(textval,test->>'Value')>0 END
            GROUP BY id
        )
        SELECT h.id AS "Id",h.exact AS "Exact",h.reason AS "Reason",
            coalesce(c.passed,0)=jsonb_array_length(@criteria::jsonb) AS "Pass"
        FROM hits h LEFT JOIN checks c ON c.id=h.id
        WHERE h.exact OR NOT EXISTS (
            SELECT term FROM named_numbers EXCEPT SELECT term FROM paired WHERE id=h.id
        )
        """;

    private static string FoldSearch(string text) => string.Concat(text.ToLowerInvariant().Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));

    private static async Task<List<Hit>> FindAsync(InventoryDbContext db, string? search,
        IReadOnlyList<FieldCriterion> criteria, CancellationToken ct)
    {
        var query = Regex.Replace(FoldSearch(search ?? ""), @"(?<=\d)\s+(?=(gb|mb|tb|kg|cm|mm|hz|pulgadas)\b)", "");
        var terms = Regex.Split(query.Trim(), @"\s+").Where(s => s.Length > 0).Distinct().ToArray();
        var filters = criteria.Select(c => c.Numeric
            ? decimal.TryParse(c.Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var n)
                ? c with { Value = n.ToString(CultureInfo.InvariantCulture) }
                : throw new InventoryValidationException("Número inválido.")
            : c.Choice || c.Key == "serialState" ? c : c with { Value = Regex.Replace(FoldSearch(c.Value), @"\s+", "") });
        return await db.Database.SqlQueryRaw<Hit>(Cells + Match, new NpgsqlParameter("all", true),
            new NpgsqlParameter("ids", Array.Empty<Guid>()), new NpgsqlParameter("terms", terms),
            new NpgsqlParameter("exact", string.Concat(terms)), new NpgsqlParameter("criteria", JsonSerializer.Serialize(filters)))
            .ToListAsync(ct);
    }

    public async Task<bool> SerialExistsAsync(string serial, Guid? except, CancellationToken ct = default)
    {
        await access.EnsureReadAsync();
        await using var db = await contexts.CreateDbContextAsync(ct);
        return await db.Database.SqlQueryRaw<Guid>("""
            SELECT "Id" AS "Value" FROM equipment
            WHERE lower(trim(coalesce(CASE WHEN "DraftPayload" IS JSON OBJECT THEN "DraftPayload"::jsonb->>'Serial' END,
                  "SerialNumber")))=lower(trim(@serial))
            """, new NpgsqlParameter("serial", serial)).AnyAsync(id => id != except, ct);
    }
}
