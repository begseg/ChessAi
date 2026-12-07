import { useEffect } from 'react'

const productName = 'ChessFace'

export function useDocumentTitle(title?: string) {
  useEffect(() => {
    document.title = title ? `${title} | ${productName}` : productName
  }, [title])
}
