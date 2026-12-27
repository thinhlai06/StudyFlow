import { apiClient } from '../../shared/apiClient'
import { useEffect, useState } from 'react'
import { Backpack, BookOpen, IdCard, KeyRound, Package, Smartphone, Wallet, Watch,
  type LucideIcon } from 'lucide-react'
import './catalog.css'

const icons: Record<string, LucideIcon> = {
  ELECTRONICS: Smartphone, WALLET_MONEY: Wallet, DOCUMENTS_CARDS: IdCard, KEYS: KeyRound,
  BAGS_BACKPACKS: Backpack, BOOKS_STATIONERY: BookOpen, CLOTHING_ACCESSORIES: Watch, OTHER: Package,
}

type Item = { code: string, name: string }
type Category = Item & { forceBlurFound: boolean, visionAvailable?: boolean }
type Zone = Item & { adjacentZoneCodes: string[] }
export type Catalog = { categories: Category[], zones: Zone[] }
export type Selection = { categoryCode: string, zoneCode: string }

async function read<T>(path: string, signal: AbortSignal): Promise<T[]> {
  const response = await apiClient('/api/v1/catalog/' + path, { signal })
  if (!response.ok) throw new Error()
  const items = await response.json()
  if (!Array.isArray(items)) throw new Error()
  return items
}

export function useCatalog() {
  const [catalog, setCatalog] = useState<Catalog>()
  const [failure, setFailure] = useState('')
  const [attempt, setAttempt] = useState(0)
  useEffect(() => {
    const controller = new AbortController()
    const signal = controller.signal
    Promise.all([read<Category>('categories', signal), read<Zone>('zones', signal)])
      .then(([categories, zones]) => {
        if (signal.aborted) return
        if (categories.length && zones.length) setCatalog({ categories, zones })
        else setFailure('Chưa có danh mục hoặc khu vực.')
      }).catch(() => {
        if (!signal.aborted) setFailure('Chưa tải được danh mục. Hãy kiểm tra kết nối.')
      })
    return () => controller.abort()
  }, [attempt])
  function retry() {
    setFailure('')
    setAttempt(n => n + 1)
  }
  return { catalog, failure, retry }
}

type Props = {
  catalog: Catalog
  value: Selection
  onChange: (next: Selection) => void
  only?: 'category' | 'zone'
  preview?: boolean
  allowUnknown?: boolean
}

export function CatalogFields({ catalog, value, onChange, preview, allowUnknown, only }: Props) {
  const category = catalog.categories.find(c => c.code === value.categoryCode)
  const zone = catalog.zones.find(z => z.code === value.zoneCode)
  const neighbors = catalog.zones.filter(z => zone?.adjacentZoneCodes.includes(z.code))
  return <div className="catalog-fields">
    {only !== 'zone' && <fieldset>
      <legend>{only === 'category' && '1. '}Danh mục đồ vật</legend>
      <div className="catalog-options">
        {catalog.categories.map(item => {
          const Icon = icons[item.code] ?? Package
          return <button key={item.code} type="button" aria-pressed={item === category}
            onClick={() => onChange({ ...value, categoryCode: item.code })}>
            <Icon size={16} strokeWidth={1.75} aria-hidden="true" />
            {item.name}
          </button>
        })}
      </div>
      {preview && <p aria-live="polite">{!category ? 'Chọn một loại đồ để xem quy tắc hiển thị ảnh.'
        : category.forceBlurFound ? 'Ảnh đồ nhặt được thuộc nhóm này bắt buộc che mờ.'
          : 'Ảnh mặc định được che mờ. Người nhặt có thể tắt chế độ này.'}</p>}
    </fieldset>}
    {only !== 'category' && <fieldset>
      <legend>Khu vực trong trường</legend>
      <div className="catalog-options">
        {catalog.zones.map(item =>
          <button key={item.code} type="button" aria-pressed={item === zone}
            onClick={() => onChange({ ...value, zoneCode: item.code })}>{item.name}</button>)}
        {allowUnknown && <button type="button" aria-pressed={!value.zoneCode}
          onClick={() => onChange({ ...value, zoneCode: '' })}>Không nhớ rõ khu vực</button>}
      </div>
      {preview && <p aria-live="polite">{zone ? 'Liền kề với ' + neighbors.map(z => z.name).join(', ') + '.'
        : 'Chọn một khu để xem các địa điểm lân cận.'}</p>}
    </fieldset>}
  </div>
}

export function CatalogPreview() {
  const { catalog, failure, retry } = useCatalog()
  const [value, setValue] = useState<Selection>({ categoryCode: '', zoneCode: '' })
  if (failure) return <div className="catalog-feedback" role="alert">
    <p>{failure}</p><button type="button" onClick={retry}>Thử lại</button>
  </div>
  if (!catalog) return <div className="catalog-loading" aria-live="polite">Đang tải danh mục…</div>
  return <CatalogFields catalog={catalog} value={value} onChange={setValue} preview />
}
