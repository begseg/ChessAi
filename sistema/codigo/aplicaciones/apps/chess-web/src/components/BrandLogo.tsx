type BrandLogoProps = {
  /** Use an empty value when the parent already supplies the accessible name. */
  wordmarkAlt?: string
  className?: string
}

/**
 * Exact brand structure emitted by legacy ChessGlobal.renderHeader.
 * The symbol uses the original legacy artwork and the wordmark remains text,
 * allowing the shared header breakpoints to resize it without raster drift.
 */
export function BrandLogo({ wordmarkAlt = 'ChessFace', className = '' }: BrandLogoProps) {
  return <>
    <span className={`cf-brand-mark ${className ? `${className}-mark` : ''}`.trim()}>
      <img src="/assets/brand/chessface-original.png" alt="" />
    </span>
    <span
      className={`cf-brand-text ${className ? `${className}-text` : ''}`.trim()}
      aria-label={wordmarkAlt || undefined}
      aria-hidden={wordmarkAlt === '' ? true : undefined}
    >Chess<span>Face</span></span>
  </>
}
