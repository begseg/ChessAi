type Props = {
  selectedCount: number;
  eligibleCount?: number;
  busy?: boolean;
  onArchive?: () => void;
  label?: string;
};

/**
 * Acción persistente de las grillas administrables. Se mantiene visible para
 * que la selección múltiple no cambie la distribución de la barra de acciones.
 */
export function BackofficeBulkArchiveButton({
  selectedCount,
  eligibleCount = selectedCount,
  busy = false,
  onArchive,
  label = "Archivar",
}: Props) {
  const disabled = busy || eligibleCount === 0 || !onArchive;
  return (
    <span className="backoffice-bulk-archive-action">
      <button
        type="button"
        className="button button-small button-ghost backoffice-bulk-archive-button"
        disabled={disabled}
        aria-disabled={disabled}
        title={
          !onArchive
            ? "Esta grilla es sólo de consulta."
            : eligibleCount === 0
              ? "Selecciona uno o varios registros activos."
              : undefined
        }
        onClick={onArchive}
      >
        {busy
          ? "Archivando…"
          : `${label}${selectedCount > 0 ? ` (${selectedCount})` : ""}`}
      </button>
    </span>
  );
}
