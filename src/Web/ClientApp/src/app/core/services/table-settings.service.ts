import { Injectable } from '@angular/core';

export interface ColumnDefinition {
  def: string;
  visible: boolean;
}

@Injectable({
  providedIn: 'root',
})
export class TableSettingsService {
  private readonly STORAGE_PREFIX = 'table_settings_';

  /**
   * Saves the visibility state of columns for a specific table.
   * @param tableKey Unique identifier for the table.
   * @param columns Current column definitions.
   */
  saveColumnVisibility(tableKey: string, columns: ColumnDefinition[]): void {
    const visibilityMap = columns.reduce((acc, col) => {
      acc[col.def] = col.visible;
      return acc;
    }, {} as Record<string, boolean>);

    localStorage.setItem(this.STORAGE_PREFIX + tableKey, JSON.stringify(visibilityMap));
  }

  /**
   * Applies saved visibility settings to the provided column definitions.
   * @param tableKey Unique identifier for the table.
   * @param defaultColumns Default column definitions.
   * @returns Updated column definitions with saved visibility applied.
   */
  applyColumnVisibility(tableKey: string, defaultColumns: ColumnDefinition[]): ColumnDefinition[] {
    const savedSettings = localStorage.getItem(this.STORAGE_PREFIX + tableKey);
    if (!savedSettings) {
      return defaultColumns;
    }

    try {
      const visibilityMap = JSON.parse(savedSettings) as Record<string, boolean>;
      return defaultColumns.map((col) => ({
        ...col,
        visible: visibilityMap[col.def] !== undefined ? visibilityMap[col.def] : col.visible,
      }));
    } catch (e) {
      console.error('Failed to parse saved table settings', e);
      return defaultColumns;
    }
  }
}
