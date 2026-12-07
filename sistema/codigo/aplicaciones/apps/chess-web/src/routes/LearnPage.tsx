import { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { useFeedback } from '../components/FeedbackDialog'
import { apiClient } from '../infrastructure/http/apiClient'
import './LearnPage.css'

type LessonCategory = { id: string; code: string; name: string; description: string; iconUrl?: string | null; audioUrl?: string | null; sortOrder: number }
type Lesson = { id: string; categoryId: string; categoryName: string; code: string; name: string; description: string; fen: string; maximumMoves: number; iconUrl?: string | null }
type LessonFilter = 'all' | 'withMoves' | 'withoutDescription'
const CATEGORY_PAGE_SIZE = 5
const LESSON_PAGE_SIZE = 8

export function LearnPage() {
  const feedback = useFeedback()
  const [categories, setCategories] = useState<LessonCategory[]>([])
  const [lessons, setLessons] = useState<Lesson[]>([])
  const [categoryId, setCategoryId] = useState('')
  const [categorySearch, setCategorySearch] = useState('')
  const [lessonSearch, setLessonSearch] = useState('')
  const [lessonFilter, setLessonFilter] = useState<LessonFilter>('all')
  const [categoryPage, setCategoryPage] = useState(1)
  const [lessonPage, setLessonPage] = useState(1)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    let active = true
    Promise.all([apiClient.get<LessonCategory[]>('/public/lesson-categories'), apiClient.get<Lesson[]>('/public/lessons')])
      .then(([categoryResult, lessonResult]) => {
        if (!active) return
        setCategories(categoryResult.data)
        setLessons(lessonResult.data)
        setCategoryId(current => current || categoryResult.data[0]?.id || '')
      })
      .catch(() => { if (active) feedback.error('No se pudo cargar Aprender', 'Inténtalo nuevamente al recuperar la conexión.') })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [feedback])

  const visibleCategories = useMemo(() => {
    const query = categorySearch.trim().toLocaleLowerCase('es')
    return !query ? categories : categories.filter(item => [item.code, item.name, item.description].some(value => value.toLocaleLowerCase('es').includes(query)))
  }, [categories, categorySearch])
  const categoryPageCount = Math.max(1, Math.ceil(visibleCategories.length / CATEGORY_PAGE_SIZE))
  const pagedCategories = useMemo(() => visibleCategories.slice((categoryPage - 1) * CATEGORY_PAGE_SIZE, categoryPage * CATEGORY_PAGE_SIZE), [categoryPage, visibleCategories])
  const activeCategory = categories.find(item => item.id === categoryId) ?? null
  const categoryLessons = useMemo(() => lessons.filter(item => item.categoryId === categoryId), [lessons, categoryId])
  const visibleLessons = useMemo(() => {
    const query = lessonSearch.trim().toLocaleLowerCase('es')
    return categoryLessons.filter(item => {
      const matchesSearch = !query || [item.code, item.name, item.description, item.categoryName].some(value => value.toLocaleLowerCase('es').includes(query))
      if (!matchesSearch) return false
      if (lessonFilter === 'withMoves') return item.maximumMoves > 0
      if (lessonFilter === 'withoutDescription') return !item.description.trim()
      return true
    })
  }, [categoryLessons, lessonFilter, lessonSearch])
  const lessonPageCount = Math.max(1, Math.ceil(visibleLessons.length / LESSON_PAGE_SIZE))
  const pagedLessons = useMemo(() => visibleLessons.slice((lessonPage - 1) * LESSON_PAGE_SIZE, lessonPage * LESSON_PAGE_SIZE), [lessonPage, visibleLessons])
  const selectCategory = (id: string) => { setCategoryId(id); setLessonSearch(''); setLessonFilter('all'); setLessonPage(1) }
  const updateCategorySearch = (value: string) => { setCategorySearch(value); setCategoryPage(1) }
  const updateLessonSearch = (value: string) => { setLessonSearch(value); setLessonPage(1) }
  const updateLessonFilter = (value: LessonFilter) => { setLessonFilter(value); setLessonPage(1) }

  return <main id="main-content" className="learn-page xt-chess-container xt-lessons-view">
    <div className="learn-card xt-card">
      <section className="learn-hero xt-lessons-hero" aria-labelledby="learn-title">
        <div className="learn-hero-copy xt-lessons-hero-copy"><span className="eyebrow xt-lessons-eyebrow">Aprende ajedrez</span><h1 id="learn-title" className="xt-titulo-principal"><span>Elige tu ruta de lecciones</span></h1><p className="xt-subtitle">Explora categorías, abre una sección y continúa con la lección que mejor encaje con tu nivel.</p></div>
        <aside className="learn-hero-panel xt-lessons-hero-panel"><span className="xt-lessons-panel-label">Ruta sugerida</span><strong>Fundamentos, táctica y estrategia</strong><p>Contenido organizado para avanzar paso a paso sin perder el tablero de vista.</p></aside>
      </section>
      <div className="xt-cont-sect">{loading ? <p className="learn-loading xt-lessons-loading" role="status">Preparando lecciones…</p> : categories.length === 0 ? <section className="learn-empty xt-lessons-empty"><strong>No se encontraron categorías disponibles.</strong></section> : <div className="learn-main xt-lessons-main">
        <aside className="learn-category-column xt-category-column" aria-label="Categorías de lecciones">
          <label className="learn-search xt-lessons-searchbar"><span aria-hidden="true">⌕</span><input aria-label="Buscar categorías" value={categorySearch} onChange={event => updateCategorySearch(event.target.value)} placeholder="Buscar categoría…" /></label>
          <div className="xt-category-strip"><button type="button" className="xt-category-scroll" aria-label="Categorías anteriores" onClick={() => setCategoryPage(page => Math.max(1, page - 1))}>‹</button><div className="learn-category-list xt-cont-categorias">{visibleCategories.length === 0 ? <p className="learn-empty-mini xt-category-empty">No hay categorías con ese filtro.</p> : pagedCategories.map(category => <button key={category.id} type="button" className={`xt-categoria ${category.id === categoryId ? 'active is-selected' : ''}`} aria-pressed={category.id === categoryId} onClick={() => selectCategory(category.id)}><span className="xt-categoria-icon">{category.iconUrl ? <img className="xt-categoria-img" src={category.iconUrl} alt="" /> : <span className="learn-icon-fallback">♟</span>}</span><span className="xt-categoria-info"><strong className="xt-categoria-nombre">{category.name}</strong><small className="xt-categoria-desc">{category.description || category.code}</small></span><b className="xt-categoria-arrow" aria-hidden="true">›</b></button>)}</div><button type="button" className="xt-category-scroll" aria-label="Categorías siguientes" onClick={() => setCategoryPage(page => Math.min(categoryPageCount, page + 1))}>›</button></div>
          {visibleCategories.length > 0 && <nav className="learn-pagination learn-category-pagination" aria-label="Paginación de categorías"><span>{visibleCategories.length} categorías disponibles</span>{categoryPageCount > 1 && <><button type="button" onClick={() => setCategoryPage(page => Math.max(1, page - 1))} disabled={categoryPage === 1}>Anterior</button><strong>{categoryPage} / {categoryPageCount}</strong><button type="button" onClick={() => setCategoryPage(page => Math.min(categoryPageCount, page + 1))} disabled={categoryPage === categoryPageCount}>Siguiente</button></>}</nav>}
        </aside>
        <section className="learn-panel xt-lessons-panel" aria-live="polite">
          {activeCategory ? <><header className="learn-panel-heading xt-lessons-panel-header"><span>{visibleLessons.length} lecciones</span><h2>{activeCategory.name}</h2><p>{activeCategory.description || 'Selecciona una lección para continuar.'}</p></header><div className="learn-panel-tools xt-lessons-panel-tools"><label className="learn-search xt-lessons-searchbar"><span aria-hidden="true">⌕</span><input aria-label="Buscar lecciones" value={lessonSearch} onChange={event => updateLessonSearch(event.target.value)} placeholder="Buscar lección…" /></label><select aria-label="Filtrar lecciones" value={lessonFilter} onChange={event => updateLessonFilter(event.target.value as LessonFilter)}><option value="all">Todas</option><option value="withMoves">Con movimientos</option><option value="withoutDescription">Sin descripción</option></select></div>
            {visibleLessons.length === 0 ? <div className="learn-panel-empty xt-lecciones-grid-empty"><strong>No hay lecciones en esta categoría.</strong></div> : <><div className="learn-lessons-grid xt-lecciones-grid-content">{pagedLessons.map((lesson, index) => <Link className="learn-lesson-card xt-leccion" key={lesson.id} to={`/aprender/lecciones/${lesson.id}`}><span className="learn-lesson-index xt-leccion-index">{String((lessonPage - 1) * LESSON_PAGE_SIZE + index + 1).padStart(2, '0')}</span><span className="xt-leccion-icon">{lesson.iconUrl ? <img className="xt-leccion-img" src={lesson.iconUrl} alt="" /> : <span className="learn-icon-fallback">♞</span>}</span><span className="learn-lesson-copy xt-leccion-info"><strong className="xt-leccion-nombre">{lesson.name}</strong><small className="xt-leccion-desc">{lesson.description || 'Sin descripción adicional.'}</small>{lesson.maximumMoves > 0 && <em className="xt-leccion-meta">↔ {lesson.maximumMoves} movimientos</em>}</span><b className="xt-leccion-arrow" aria-hidden="true">›</b></Link>)}</div><nav className="learn-pagination xt-lesson-pagination" aria-label="Paginación de lecciones"><span>{visibleLessons.length} lecciones</span>{lessonPageCount > 1 && <><button type="button" onClick={() => setLessonPage(page => Math.max(1, page - 1))} disabled={lessonPage === 1}>Anterior</button><strong>{lessonPage} / {lessonPageCount}</strong><button type="button" onClick={() => setLessonPage(page => Math.min(lessonPageCount, page + 1))} disabled={lessonPage === lessonPageCount}>Siguiente</button></>}</nav></>}</> : <div className="learn-panel-empty xt-lessons-panel-empty"><strong>Selecciona una categoría</strong><span>Las lecciones disponibles aparecerán aquí.</span></div>}
        </section>
      </div>}
      <footer className="learn-actions xt-lessons-actions"><Link className="button button-ghost xt-btn-volver" to="/entrenar">← Volver</Link></footer>
      </div></div>
  </main>
}
