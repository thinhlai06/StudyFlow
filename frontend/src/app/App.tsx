import { ShieldCheck } from 'lucide-react'
import './App.css'

export function App() {
  return (
    <main className="welcome">
      <ShieldCheck size={32} strokeWidth={1.75} aria-hidden="true" />
      <h1>CampusFind</h1>
      <p>Tìm và trao trả đồ thất lạc trong khuôn viên trường.</p>
      <p role="status">Bảng tin đang được chuẩn bị.</p>
    </main>
  )
}
