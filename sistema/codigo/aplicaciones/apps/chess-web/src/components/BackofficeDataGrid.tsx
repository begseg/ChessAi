import { useMemo, useState, type ReactNode } from "react";
import { BackofficePagination, useBackofficePagination } from "./Pagination";

export type BackofficeGridColumn<T> = {
  id: string;
  title: string;
  render: (row: T) => ReactNode;
  sortValue?: (row: T) => string | number | null | undefined;
  className?: string;
};

type Props<T> = {
  rows: readonly T[];
  columns: readonly BackofficeGridColumn<T>[];
  rowKey: (row: T) => string;
  label: string;
  emptyMessage: string;
  pageSize?: number;
  initialSort?: { columnId: string; direction?: "ascending" | "descending" };
  onRowActivate?: (row: T) => void;
  selectedKeys?: readonly string[];
  onSelectedKeysChange?: (keys: string[]) => void;
  isRowSelectable?: (row: T) => boolean;
  rowLabel?: (row: T) => string;
};

/**
 * Shared replacement for the legacy Browse grid. Filtering belongs to the
 * parent route; this component owns only deterministic client-side ordering,
 * accessible headers, empty state and pagination.
 */
export function BackofficeDataGrid<T>({
  rows,
  columns,
  rowKey,
  label,
  emptyMessage,
  pageSize,
  initialSort,
  onRowActivate,
  selectedKeys = [],
  onSelectedKeysChange,
  isRowSelectable = () => true,
  rowLabel = rowKey,
}: Props<T>) {
  const [sort, setSort] = useState<{
    columnId: string;
    direction: "ascending" | "descending";
  } | null>(
    initialSort
      ? {
          columnId: initialSort.columnId,
          direction: initialSort.direction ?? "ascending",
        }
      : null,
  );
  const sortedRows = useMemo(() => {
    if (!sort) return [...rows];
    const column = columns.find((item) => item.id === sort.columnId);
    if (!column?.sortValue) return [...rows];
    const direction = sort.direction === "ascending" ? 1 : -1;
    return [...rows].sort(
      (left, right) =>
        String(column.sortValue!(left) ?? "").localeCompare(
          String(column.sortValue!(right) ?? ""),
          "es-PE",
          { numeric: true, sensitivity: "base" },
        ) * direction,
    );
  }, [columns, rows, sort]);
  const pagination = useBackofficePagination(sortedRows, pageSize);
  const changeSort = (column: BackofficeGridColumn<T>) => {
    if (!column.sortValue) return;
    setSort((current) =>
      current?.columnId === column.id
        ? {
            columnId: column.id,
            direction:
              current.direction === "ascending" ? "descending" : "ascending",
          }
        : { columnId: column.id, direction: "ascending" },
    );
  };
  const selectionEnabled = Boolean(onSelectedKeysChange);
  const selectablePageRows = pagination.pageItems.filter(isRowSelectable);
  const selectedSet = new Set(selectedKeys);
  const allPageRowsSelected =
    selectablePageRows.length > 0 &&
    selectablePageRows.every((row) => selectedSet.has(rowKey(row)));
  const togglePage = (checked: boolean) => {
    const pageKeys = new Set(selectablePageRows.map(rowKey));
    onSelectedKeysChange?.(
      checked
        ? [...new Set([...selectedKeys, ...pageKeys])]
        : selectedKeys.filter((key) => !pageKeys.has(key)),
    );
  };
  const toggleRow = (row: T, checked: boolean) => {
    const key = rowKey(row);
    onSelectedKeysChange?.(
      checked
        ? [...new Set([...selectedKeys, key])]
        : selectedKeys.filter((selectedKey) => selectedKey !== key),
    );
  };
  const activateRow = (row: T) => onRowActivate?.(row);
  return (
    <>
      <div className="record-grid-scroll">
        <table className="record-grid">
          <thead>
            <tr>
              {selectionEnabled && (
                <th className="record-grid-selection">
                  <input
                    type="checkbox"
                    aria-label={`Seleccionar registros visibles de ${label}`}
                    checked={allPageRowsSelected}
                    disabled={selectablePageRows.length === 0}
                    onChange={(event) => togglePage(event.target.checked)}
                  />
                </th>
              )}
              {columns.map((column) => (
                <th
                  key={column.id}
                  className={column.className}
                  aria-sort={
                    sort?.columnId === column.id ? sort.direction : undefined
                  }
                >
                  {column.sortValue ? (
                    <button
                      type="button"
                      className="record-grid-sort"
                      onClick={() => changeSort(column)}
                    >
                      {column.title}
                      <span aria-hidden="true">
                        {sort?.columnId === column.id
                          ? sort.direction === "ascending"
                            ? " ↑"
                            : " ↓"
                          : " ↕"}
                      </span>
                    </button>
                  ) : (
                    column.title
                  )}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {pagination.pageItems.length === 0 ? (
              <tr>
                <td
                  className="record-grid-empty"
                  colSpan={columns.length + (selectionEnabled ? 1 : 0)}
                >
                  {emptyMessage}
                </td>
              </tr>
            ) : (
              pagination.pageItems.map((row) => {
                const key = rowKey(row);
                const selectable = isRowSelectable(row);
                return (
                  <tr
                    key={key}
                    data-record-id={key}
                    className={
                      onRowActivate ? "record-grid-clickable" : undefined
                    }
                    tabIndex={onRowActivate ? 0 : undefined}
                    onClick={
                      onRowActivate
                        ? (event) => {
                            if (
                              !(event.target as HTMLElement).closest(
                                "button,a,input,select,textarea,label",
                              )
                            )
                              activateRow(row);
                          }
                        : undefined
                    }
                    onKeyDown={
                      onRowActivate
                        ? (event) => {
                            if (event.key === "Enter") {
                              event.preventDefault();
                              activateRow(row);
                            }
                          }
                        : undefined
                    }
                  >
                    {selectionEnabled && (
                      <td className="record-grid-selection">
                        <input
                          type="checkbox"
                          aria-label={`Seleccionar ${rowLabel(row)}`}
                          checked={selectedSet.has(key)}
                          disabled={!selectable}
                          onChange={(event) =>
                            toggleRow(row, event.target.checked)
                          }
                        />
                      </td>
                    )}
                    {columns.map((column) => (
                      <td key={column.id} className={column.className}>
                        {column.render(row)}
                      </td>
                    ))}
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>
      <BackofficePagination {...pagination} label={label} />
    </>
  );
}
