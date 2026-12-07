export type PaymentReviewExport = {
  academyName: string;
  offeringName: string;
  studentName: string;
  studentEmail: string;
  amount: number;
  reference: string;
  status: string;
  reviewNote: string;
  submittedAtUtc: string;
  reviewedAtUtc?: string;
  reviewedByName?: string;
};

const escapeCsv = (value: string | number) => `"${String(value).replaceAll('"', '""')}"`;

export function paymentReviewCsv(payments: PaymentReviewExport[]) {
  return ["Academia,Oferta,Alumno,Correo,Monto,Referencia,Estado,Observación,Enviado,Revisado,Revisor", ...payments.map((item) =>
    [item.academyName, item.offeringName, item.studentName, item.studentEmail, item.amount, item.reference, item.status, item.reviewNote, item.submittedAtUtc, item.reviewedAtUtc ?? "", item.reviewedByName ?? ""].map(escapeCsv).join(","),
  )].join("\r\n");
}

export function downloadPaymentReviewCsv(payments: PaymentReviewExport[]) {
  const blob = new Blob([paymentReviewCsv(payments)], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = "chessface-cobranzas-manuales.csv";
  anchor.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 0);
}
