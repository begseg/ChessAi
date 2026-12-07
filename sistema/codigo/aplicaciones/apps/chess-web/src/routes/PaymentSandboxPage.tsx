import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faArrowLeft, faFlask, faLock, faShieldHalved } from '@fortawesome/free-solid-svg-icons'
import { useFeedback } from '../components/FeedbackDialog'
import { useDocumentTitle } from '../features/navigation/useDocumentTitle'
import './PaymentSandboxPage.css'

export function PaymentSandboxPage() {
  const feedback = useFeedback()
  const [reference, setReference] = useState('LOCAL-TEST-001')
  const [amount, setAmount] = useState('1.00')
  const [checked, setChecked] = useState(false)
  useDocumentTitle('Sandbox de cobranzas')
  const runPreflight = (event: FormEvent) => {
    event.preventDefault()
    const parsedAmount = Number(amount)
    if (reference.trim().length < 3 || !Number.isFinite(parsedAmount) || parsedAmount <= 0 || parsedAmount > 999999) {
      feedback.error('Datos de prueba inválidos', 'Usa una referencia de tres caracteres o más y un monto local entre 0.01 y 999999.')
      return
    }
    setChecked(true)
    feedback.success('Sandbox validado', 'No se creó una preferencia, no se procesó un pago y no se modificó ninguna matrícula.')
  }
  return <main className="payment-sandbox-page"><section className="payment-sandbox-card"><Link className="payment-sandbox-back" to="/admin/consultas/cobranzas"><FontAwesomeIcon icon={faArrowLeft} /> Volver a cobranzas</Link><span className="payment-sandbox-eyebrow"><FontAwesomeIcon icon={faFlask} /> Solo entorno local</span><h1>Sandbox de cobranzas</h1><p>Reemplaza el antiguo `ChessPaymentTest`: valida el recorrido técnico sin cargar Mercado Pago, sin claves, sin preferencias y sin transacciones reales.</p><section className="payment-sandbox-guard"><FontAwesomeIcon icon={faShieldHalved} /><div><strong>Sin efectos sobre datos</strong><span>Esta herramienta no llama al API de cobros, no aprueba pagos y no altera matrículas.</span></div></section><form className="admin-form" onSubmit={runPreflight}><label>Referencia de prueba<input required minLength={3} maxLength={160} value={reference} onChange={(event) => { setReference(event.target.value); setChecked(false) }} /></label><label>Monto de prueba (S/)<input required type="number" min="0.01" max="999999" step="0.01" value={amount} onChange={(event) => { setAmount(event.target.value); setChecked(false) }} /></label><button className="button button-green" type="submit"><FontAwesomeIcon icon={faLock} /> Ejecutar validación local</button></form>{checked && <section className="payment-sandbox-result" role="status"><h2>Preflight correcto</h2><dl><div><dt>Referencia</dt><dd>{reference.trim()}</dd></div><div><dt>Monto simulado</dt><dd>S/ {Number(amount).toFixed(2)}</dd></div><div><dt>Resultado</dt><dd>Sin transacción ni persistencia</dd></div></dl><p>Para integrar un proveedor real se requiere contrato, sandbox autorizado, secreto gestionado, webhook firmado y pruebas de reversa.</p></section>}</section></main>
}
