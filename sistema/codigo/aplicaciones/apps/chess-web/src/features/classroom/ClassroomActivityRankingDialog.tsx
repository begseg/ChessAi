import "./ClassroomExerciseResultsDialog.css";

export type ClassroomActivityRankingItem = {
  studentUserId: string;
  studentName: string;
  completedCount: number;
  totalCount: number;
  score: number;
  maximumScore: number;
  rank: number;
  lastCompletedAtUtc: string | null;
};

export type ClassroomActivityRanking = {
  publicationId: string;
  classroomSessionId: string;
  courseActivityId: string;
  activityName: string;
  activityType: string;
  publishedAtUtc: string;
  results: ClassroomActivityRankingItem[];
};

export function ClassroomActivityRankingDialog({ publication, onClose }: { publication: ClassroomActivityRanking; onClose: () => void }) {
  return <div className="classroom-results-backdrop" role="presentation">
    <section className="classroom-results-dialog" role="dialog" aria-modal="true" aria-labelledby="classroom-activity-results-title">
      <button type="button" className="classroom-results-close" aria-label="Cerrar resultados" onClick={onClose}>×</button>
      <h2 id="classroom-activity-results-title">Resultados de {publication.activityName}</h2>
      <p>Ranking publicado por el docente</p>
      {publication.results.length === 0 ? <p>No hay alumnos matriculados en este grupo.</p> :
        <div className="classroom-results-table-wrap"><table className="classroom-results-table">
          <thead><tr><th>Alumno</th><th>Completado</th><th>Puntaje</th><th>Puesto</th></tr></thead>
          <tbody>{publication.results.map((item) => <tr key={item.studentUserId}><td>{item.studentName}</td><td>{item.completedCount} / {item.totalCount}</td><td>{item.score} / {item.maximumScore}</td><td>{item.rank}</td></tr>)}</tbody>
        </table></div>}
    </section>
  </div>;
}
