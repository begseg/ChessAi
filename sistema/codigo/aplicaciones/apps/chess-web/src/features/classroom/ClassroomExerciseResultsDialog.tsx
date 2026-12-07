import "./ClassroomExerciseResultsDialog.css";

export type ClassroomExerciseResultItem = {
  studentUserId: string;
  studentName: string;
  exerciseCount: number;
  score: number;
  rank: number;
  lastFinishedAtUtc: string | null;
};

export type ClassroomExerciseResults = {
  publicationId: string;
  classroomSessionId: string;
  publishedAtUtc: string;
  results: ClassroomExerciseResultItem[];
};

export function ClassroomExerciseResultsDialog({ publication, onClose }: { publication: ClassroomExerciseResults; onClose: () => void }) {
  return <div className="classroom-results-backdrop" role="presentation">
    <section className="classroom-results-dialog" role="dialog" aria-modal="true" aria-labelledby="classroom-results-title">
      <button type="button" className="classroom-results-close" aria-label="Cerrar resultados" onClick={onClose}>×</button>
      <h2 id="classroom-results-title">Resultados del ejercicio</h2>
      <p>Ranking publicado por el docente</p>
      {publication.results.length === 0 ? <p>No hay alumnos registrados en la asistencia de esta sesión.</p> :
        <div className="classroom-results-table-wrap"><table className="classroom-results-table">
          <thead><tr><th>Alumno</th><th>Núm. ejercicio</th><th>Puntaje</th><th>Puesto</th></tr></thead>
          <tbody>{publication.results.map((item) => <tr key={item.studentUserId}><td>{item.studentName}</td><td>{item.exerciseCount}</td><td>{item.score}</td><td>{item.rank}</td></tr>)}</tbody>
        </table></div>}
    </section>
  </div>;
}
