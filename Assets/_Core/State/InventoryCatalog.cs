using System;
using System.Collections.Generic;

namespace Perceptron.Core.State
{
    public readonly struct ItemCatalogEntry
    {
        public readonly string ItemId;
        public readonly string DisplayNameSpanish;
        public readonly string DescriptionSpanish;

        public ItemCatalogEntry(string itemId, string displayNameSpanish, string descriptionSpanish)
        {
            ItemId = itemId;
            DisplayNameSpanish = displayNameSpanish;
            DescriptionSpanish = descriptionSpanish;
        }
    }

    /// <summary>
    /// Pure C# Spanish metadata for collectible crystals, notes, and certifications.
    /// </summary>
    public static class InventoryCatalog
    {
        private static readonly Dictionary<string, ItemCatalogEntry> KnownItems =
            new Dictionary<string, ItemCatalogEntry>(StringComparer.OrdinalIgnoreCase)
            {
                ["cristal_naranja"] = new ItemCatalogEntry(
                    "cristal_naranja",
                    "Cristal de Datos Naranja",
                    "Muestra limpia verificada junto a Nimbo en Aldea Brisa."),
                ["cristal_brisa"] = new ItemCatalogEntry(
                    "cristal_brisa",
                    "Cristal Resonante de Brisa",
                    "Registro ambiental hallado con el Escaneo de Datos de Nimbo."),
                ["cert_datos_basico"] = new ItemCatalogEntry(
                    "cert_datos_basico",
                    "Insignia: Limpieza de Datos",
                    "Acredita la restauración de la terminal de Aldea Brisa sin ruido."),
                ["notas_mito"] = new ItemCatalogEntry(
                    "notas_mito",
                    "Cuaderno de Campo de Mito",
                    "Apuntes personales sobre la Red Raíz y la Tormenta de Ruido."),
                ["muestra_luma"] = new ItemCatalogEntry(
                    "muestra_luma",
                    "Registro de Calibración de Luma",
                    "Conjunto de referencia guardado en el Laboratorio de la Dra. Luma.")
            };

        public static ItemCatalogEntry Describe(string itemId)
        {
            if (!string.IsNullOrWhiteSpace(itemId) && KnownItems.TryGetValue(itemId.Trim(), out ItemCatalogEntry entry))
            {
                return entry;
            }
            string safe = string.IsNullOrWhiteSpace(itemId) ? "item" : itemId.Trim();
            return new ItemCatalogEntry(safe, safe, "Recurso recolectado en el Archipiélago Sintético.");
        }
    }
}
