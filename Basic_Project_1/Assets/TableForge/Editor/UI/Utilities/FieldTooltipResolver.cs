// [Project] SO Tooltip 표시: 프로젝트에서 추가한 파일 (TableForge 원본에는 없음)
using System.Reflection;
using UnityEngine;

namespace TableForge.Editor.UI
{
    /// <summary>
    /// Resolves the [Tooltip] text of the serialized field shown by a column anchor.
    /// </summary>
    internal static class FieldTooltipResolver
    {
        /// <summary>
        /// Returns the tooltip of the field behind the given column, or an empty string.
        /// </summary>
        /// <param name="anchor">The header anchor. Only columns map to fields.</param>
        public static string Resolve(CellAnchor anchor)
        {
            if (anchor is not Column column || column.Table == null)
                return string.Empty;

            foreach (Row row in column.Table.OrderedRows)
            {
                foreach (Cell cell in row.Cells.Values)
                {
                    if (cell.column != column) continue;

                    FieldInfo field = cell.fieldInfo?.FieldInfo;
                    return field?.GetCustomAttribute<TooltipAttribute>()?.tooltip ?? string.Empty;
                }
            }

            return string.Empty;
        }
    }
}
