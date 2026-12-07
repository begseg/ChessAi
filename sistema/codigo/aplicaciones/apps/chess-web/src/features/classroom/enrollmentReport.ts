export type EnrollmentExport = {
  studentName: string;
  studentEmail: string;
  status: string;
  amount: number;
  availableSessions: number;
  createdAtUtc: string;
};

const escapeCsv = (value: string | number) => `"${String(value).replaceAll('"', '""')}"`;

export function enrollmentCsv(enrollments: EnrollmentExport[]) {
  return ["Alumno,Correo,Estado,Monto,Sesiones disponibles,Registrada", ...enrollments.map((item) =>
    [item.studentName, item.studentEmail, item.status, item.amount, item.availableSessions, item.createdAtUtc].map(escapeCsv).join(","),
  )].join("\r\n");
}

export function downloadEnrollmentCsv(offeringId: string, enrollments: EnrollmentExport[]) {
  const blob = new Blob([enrollmentCsv(enrollments)], { type: "text/csv;charset=utf-8" });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement("a");
  anchor.href = url;
  anchor.download = `chessface-matriculas-${offeringId}.csv`;
  anchor.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 0);
}
