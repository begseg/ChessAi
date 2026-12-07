export type SubscriptionExport = {
  academyName: string;
  offeringName: string;
  studentName: string;
  studentEmail: string;
  amount: number;
  frequency: number;
  frequencyUnit: string;
  status: string;
  createdAtUtc: string;
  updatedAtUtc?: string;
  cancellationNote?: string;
  cancelledByName?: string;
};

const escapeCsv = (value: string | number) => `"${String(value).replaceAll('"', '""')}"`;

export function subscriptionCsv(subscriptions: SubscriptionExport[]) {
  return ["Academia,Oferta,Alumno,Correo,Monto,Frecuencia,Unidad,Estado,Creada,Actualizada,Motivo de cancelación,Cancelada por", ...subscriptions.map((item) =>
    [item.academyName, item.offeringName, item.studentName, item.studentEmail, item.amount, item.frequency, item.frequencyUnit, item.status, item.createdAtUtc, item.updatedAtUtc ?? "", item.cancellationNote ?? "", item.cancelledByName ?? ""].map(escapeCsv).join(","),
  )].join("\r\n");
}

export function downloadSubscriptionCsv(subscriptions: SubscriptionExport[]) {
  const blob = new Blob([subscriptionCsv(subscriptions)], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = "chessface-suscripciones.csv";
  anchor.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 0);
}
