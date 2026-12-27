import { useId, useState } from 'react'
import type { Catalog } from './CatalogFields'

type Props = {
  category?: Catalog['categories'][number]
  photo?: File
  blurred?: boolean
}

export function VisionConsent({ category, photo, blurred }: Props) {
  if (!category?.visionAvailable || category.forceBlurFound || !photo || blurred) return null
  return <PhotoConsent key={category.code} photo={photo} />
}

function PhotoConsent({ photo }: { photo: File }) {
  const description = useId()
  const [approved, setApproved] = useState<File>()
  return <>
    <label className="lost-checkbox">
      <input type="checkbox" name="visionConsent" value="true" aria-describedby={description}
        checked={approved === photo} onChange={e => setApproved(e.target.checked ? photo : undefined)} />
      Tôi đồng ý gửi ảnh đầu tiên qua OpenRouter để tìm đồ tương tự và xác nhận ảnh không có thông tin cá nhân.
    </label>
    <small id={description}>Tùy chọn. Google và OpenRouter có thể lưu ảnh hoặc dùng ảnh để cải thiện mô hình.
      Bạn vẫn có thể đăng tin và nhận gợi ý khi bỏ chọn.</small>
  </>
}
