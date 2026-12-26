import { useEffect, useLayoutEffect, useRef, useState, type ReactNode } from 'react'
import { ArrowLeft, BadgeCheck, ChevronRight, Clock3, History, Images, LockKeyhole, MessageCircleQuestion, XCircle, ZoomIn } from 'lucide-react'
import { AccessibleDialog, BlurredPrivacyImage, ChainOfCustodyStrip, NoticeBanner } from '../../shared/components'
import { reportLabel, StatusLabelMap } from '../../shared/StatusLabelMap'
import { photoUrl } from '../reports/reportClient'
import { HandoverForm } from '../claims/Handover'
import { apiClient } from '../../shared/apiClient'
import { failure, localTime, review, type Case, type Decision, type Dossier, type Entry, type Queue, type Tab } from './review'
import { Removal } from './Removal'
import './workbench.css'

const queueUrl = '/moderation/queue'
const tabs = Object.keys(StatusLabelMap.tab) as Tab[]
const percent = (n: number) => (n*100).toLocaleString('vi-VN',{maximumFractionDigits:2}) + '%'

export function Load<T>({path, children}: {path:string, children:(result:T)=>ReactNode}) {
  const [data,setData] = useState<T>()
  const [error,setError] = useState('')
  const [attempt,setAttempt] = useState(0)
  useEffect(() => {
    let live = true
    function restore(event: PageTransitionEvent) { if (event.persisted) location.reload() }
    window.addEventListener('pageshow',restore)
    review<T>(path).then(value => { if (live) setData(value) })
      .catch(e => { if (live) setError(failure(e)) })
    return () => { live = false; window.removeEventListener('pageshow',restore) }
  },[path,attempt])
  if (error) return <NoticeBanner tone="rust">{error}
    <button onClick={() => { setError(''); setAttempt(attempt+1) }}>Thử lại</button>
  </NoticeBanner>
  return data ? children(data) : <div role="status">Đang tải hồ sơ…<div className="cf-skeleton" /></div>
}

export function ModerationQueue() {
  const params = new URLSearchParams(location.search)
  const tab = tabs.find(key => key === params.get('tab')) ?? 'PENDING_REVIEW'
  const page = Math.max(1,parseInt(params.get('page') ?? '1',10) || 1)
  const query = '?tab=' + tab + '&page='
  return <main className="review review-queue">
    <h1>Hàng đợi xác minh</h1>
    <nav className="review-tabs" aria-label="Nhóm hồ sơ">
      {tabs.map(key => <a key={key} aria-current={tab===key ? 'page' : undefined}
        href={queueUrl + '?tab=' + key}>{StatusLabelMap.tab[key]}</a>)}
    </nav>
    <Load<Queue> path={'queue'+query+page}>{({items,meta}) => <>
      <p className="review-summary">{meta.totalItems} hồ sơ · {StatusLabelMap.tab[tab]}</p>
      {!items.length ? <p className="review-empty">Chưa có hồ sơ trong nhóm này.</p> :
        <ul className="review-list">{items.map(item => {
          const date = item.handoverExpiresAt ?? item.oldestWaitingAt
          return <li key={item.foundReportId}><a href={'/moderation/reports/'+item.foundReportId}>
            <span><code>{item.caseCode}</code>{item.isSensitiveCategory && <small>Nhạy cảm</small>}</span>
            <span><strong>{item.title}</strong><span>{item.categoryName} · {item.zoneName ?? 'Chưa rõ khu vực'}</span></span>
            <span>{item.approvedClaimantName ?? (item.totalClaimCount + ' yêu cầu')}
              {item.pendingClaimCount > 0 && <span>{item.pendingClaimCount} chờ duyệt</span>}
            </span>
            <span>{item.isOverdue && <b><Clock3 size={15} aria-hidden="true" />Quá hạn</b>}
              {date ? <time dateTime={date}>{item.handoverExpiresAt ? 'Hạn ' : 'Từ '}{localTime(date)}</time> :
                reportLabel(item.status,'FOUND')}</span>
            <ChevronRight size={18} aria-hidden="true" />
          </a></li>
        })}</ul>}
      {meta.totalPages>1 && <nav className="review-pages" aria-label="Phân trang">
        {page>1 && <a href={query+(page-1)}>Trang trước</a>}
        <span>Trang {page} / {meta.totalPages}</span>
        {page<meta.totalPages && <a href={query+(page+1)}>Trang sau</a>}
      </nav>}
    </>}</Load>
  </main>
}

function Audit({id, close}: {id:string,close:()=>void}) {
  return <AccessibleDialog title="Nhật ký kiểm toán" onDismiss={close}>
    <Load<{items:Entry[]}> path={'reports/'+id+'/audit-logs'}>{({items}) =>
      items.length ? <ol className="review-log">{items.map(e => <li key={e.id}>
        <time dateTime={e.createdAt}>{localTime(e.createdAt)}</time>
        <strong>{StatusLabelMap.audit[e.action]}</strong>
        <span>{e.actorName} · {e.targetSummary}</span>
        {e.reason && <p>{e.reason}</p>}
      </li>)}</ol> : <p>Hồ sơ chưa có quyết định kiểm duyệt.</p>}
    </Load>
  </AccessibleDialog>
}

function DecisionDialog({claim, action, close, update}: {
  claim:Dossier, action:Decision, close:()=>void, update:(result:Case)=>void
}) {
  const ask = action === 'request-info'
  const [reason,setReason] = useState('')
  const [busy,setBusy] = useState(false)
  const [error,setError] = useState('')
  async function confirm() {
    if (busy || reason.trim().length < 10) return
    setBusy(true)
    try { update(await review<Case>('claims/'+claim.id+'/'+action,{reason:reason.trim()})) }
    catch (e) { setError(failure(e)); setBusy(false) }
  }
  return <AccessibleDialog title={ask ? 'Hỏi thêm bằng chứng' : 'Từ chối yêu cầu'} onDismiss={() => { if (!busy) close() }}>
    <div className="review-decision">
      <strong>Người nhận · {claim.claimantName}</strong>
      <NoticeBanner tone="ochre">Không tiết lộ chi tiết từ ghi chú bí mật. Người gửi sẽ đọc được nội dung này.</NoticeBanner>
      <label>{ask ? 'Câu hỏi cần làm rõ' : 'Lý do từ chối'} (10–1000 ký tự)
        <textarea rows={4} maxLength={1000} value={reason} onChange={e => setReason(e.target.value)} disabled={busy} />
      </label>
      {error && <NoticeBanner tone="rust">{error}<button onClick={() => location.reload()}>Tải lại</button></NoticeBanner>}
      <button className={'cf-action' + (ask ? '' : ' review-reject')} disabled={busy || reason.trim().length < 10} onClick={confirm}>
        {ask ? 'Gửi câu hỏi' : 'Xác nhận từ chối'}
      </button>
    </div>
  </AccessibleDialog>
}

function canReview(claim: Dossier) {
  return claim.status === 'PENDING' || claim.status === 'NEED_MORE_INFO'
}

function ApprovalDialog({item, claim, seen, close, select, update}: {
  item:Case, claim:Dossier, seen:Set<string>, close:()=>void, select:(id:string)=>void, update:(result:Case)=>void
}) {
  const others = item.claims.filter(c => c.id !== claim.id && canReview(c))
  const unseen = others.filter(c => !seen.has(c.id))
  const [note,setNote] = useState('')
  const [busy,setBusy] = useState(false)
  const [error,setError] = useState('')
  async function confirm() {
    if (busy || error) return
    setBusy(true)
    try {
      update(await review<Case>('claims/'+claim.id+'/approve',{note:note.trim() || null}))
    } catch (e) {
      setError(failure(e))
      setBusy(false)
    }
  }
  return <AccessibleDialog title="Phê duyệt trao trả" onDismiss={() => { if (!busy) close() }}>
    <div className="review-decision">
      <p>Cấp phiếu nhận <strong>{item.title}</strong> cho <strong>{claim.claimantName}</strong> trong 72 giờ.</p>
      {others.length > 0 && <p>Yêu cầu sẽ tạm giữ · {others.map(c => c.claimantName).join(', ')}</p>}
      {unseen.length > 0 && <NoticeBanner tone="ochre">
        <strong>Bạn chưa xem yêu cầu của {unseen.map(c => c.claimantName).join(', ')}.</strong>
        <button className="review-tool" disabled={busy} onClick={() => { close(); select(unseen[0].id) }}>Quay lại xem</button>
      </NoticeBanner>}
      <label>Ghi chú cho nhật ký (không bắt buộc)
        <textarea rows={3} maxLength={500} value={note} disabled={busy} onChange={event => setNote(event.target.value)} />
      </label>
      {error ? <NoticeBanner tone="rust">{error}
        <button onClick={() => location.reload()}>Tải lại trạng thái</button>
      </NoticeBanner> : <button className="cf-action" disabled={busy} onClick={confirm}>
        {busy ? 'Đang phê duyệt…' : 'Xác nhận phê duyệt'}
      </button>}
    </div>
  </AccessibleDialog>
}

function Narrative({claim}: {claim:Dossier}) {
  const alert = claim.poachingAlert
  const match = claim.linkedMatchBreakdown
  const labels = {INITIAL_PROOF:'Bằng chứng ban đầu',QUESTION:'Câu hỏi của kiểm duyệt viên',SUPPLEMENT:'Bằng chứng bổ sung'}
  return <>
    <div className="review-person"><strong>{claim.claimantName}</strong><span>{StatusLabelMap.claim[claim.status]}</span></div>
    <div className="review-caption">{claim.claimantEmail} · Tham gia {localTime(claim.claimantAccountCreatedAt).slice(8)}
      {claim.claimantPastRejections > 0 && <b> · {claim.claimantPastRejections} lần bị từ chối hoặc thu hồi</b>}</div>
    {alert && <NoticeBanner tone="rust">{alert.message} <a href={'/reports/'+alert.conflictingLostReportId}
      target="_blank" rel="noreferrer">{alert.conflictingLostCaseCode} · {percent(alert.matchScore)}</a></NoticeBanner>}
    {claim.linkedLostReportId && <NoticeBanner tone={claim.linkedLostCreatedBeforeFound ? 'teal' : 'indigo'}>
      {claim.linkedLostCreatedBeforeFound ? 'Đã báo mất trước khi đăng tin nhặt' : 'Tin báo mất liên kết'} · <a
        href={'/reports/'+claim.linkedLostReportId} target="_blank" rel="noreferrer">{claim.linkedLostCaseCode} · {claim.linkedLostTitle}</a>
      {claim.linkedLostPrivateProofNote && <p>Ghi chú riêng · {claim.linkedLostPrivateProofNote}</p>}
    </NoticeBanner>}
    {match && <div className="review-scores">
      <b>Khớp {percent(match.totalScore)}</b>
      <span>Văn bản {percent(match.textScore)}</span>
      <span>{match.imageScore == null ? 'Không tính ảnh' : 'Ảnh '+percent(match.imageScore)}</span>
      <span>Ngữ cảnh {percent(match.contextScore)}</span>
    </div>}
    <ol className="review-log">{claim.qaHistory.map((entry,i) => <li key={i}>
      <time dateTime={entry.createdAt}>{localTime(entry.createdAt)}</time>
      <strong>{labels[entry.kind]}</strong>
      <p>{entry.content}</p>
    </li>)}</ol>
    {claim.status==='REJECTED' && <NoticeBanner tone="rust">{claim.moderatorNote}</NoticeBanner>}
  </>
}

async function evidenceUrl(claimId: string, imageId: string) {
  const result = await apiClient('/api/v1/claims/'+claimId+'/evidence/'+imageId+'/url',{cache:'no-store'})
  if (!result.ok) throw new Error()
  return (await result.json()).url
}

function Compare({original,evidence,note,close}: {original:ReactNode, evidence:ReactNode, note?:string, close:()=>void}) {
  const [zoom,setZoom] = useState(1)
  const stage = useRef<HTMLDivElement>(null)
  useLayoutEffect(() => {
    for (const pane of stage.current!.querySelectorAll('.compare-scroll')) {
      pane.scrollLeft = (pane.scrollWidth - pane.clientWidth) / 2
      pane.scrollTop = (pane.scrollHeight - pane.clientHeight) / 2
    }
  }, [zoom])
  return <AccessibleDialog title="So sánh ảnh" onDismiss={close}>
    <div className="compare-tools" role="group" aria-label="Độ phóng đại">
      <ZoomIn size={18} aria-hidden="true" />
      {[1,1.6,2.2].map(value => <button key={value} aria-pressed={zoom===value}
        onClick={() => setZoom(value)}>{value}x</button>)}
    </div>
    <div className="compare-stage" ref={stage}>
      {[original,evidence].map((photo,index) => <section key={index}>
        <h3>{index===0 ? 'Ảnh gốc của người nhặt' : 'Ảnh bằng chứng'}</h3>
        <div className="compare-scroll" tabIndex={0} role="region" aria-label={index===0 ? 'Ảnh gốc' : 'Bằng chứng'}>
          <div style={{width:zoom*100+'%',height:zoom*100+'%'}}>{photo}</div>
        </div>
      </section>)}
    </div>
    <div className="compare-note"><LockKeyhole size={18} aria-hidden="true" />{note || 'Chưa có ghi chú bí mật.'}</div>
  </AccessibleDialog>
}

function Desk({initial}: {initial:Case}) {
  const [item,setItem] = useState(initial)
  const [removed,setRemoved] = useState(false)
  const [selected,setSelected] = useState(() => initial.claims.find(c=>c.status==='APPROVED')?.id ?? initial.claims[0]?.id)
  const [seen,setSeen] = useState(() => new Set([selected]))
  const [index,setIndex] = useState(0)
  const [evidenceIndex,setEvidenceIndex] = useState(0)
  const [modal,setModal] = useState<Decision|'approve'|'compare'|'audit'>()
  const [notice,setNotice] = useState('')
  const claim = item.claims.find(c => c.id === selected)
  const image = item.images[index]
  const proof = claim?.evidencePhotos[evidenceIndex]
  const canCompare = !removed && !!(image && proof)
  const close = () => setModal(undefined)
  // The shortcut must be active in the same commit as the evidence images.
  useLayoutEffect(() => {
    function key(event: KeyboardEvent) {
      if (!canCompare || event.key.toLowerCase()!=='z' || event.repeat || event.ctrlKey || event.metaKey ||
          event.altKey || document.querySelector('dialog[open]') || (event.target instanceof HTMLElement &&
          event.target.closest('input,textarea,select,[contenteditable]'))) return
      setModal('compare')
    }
    window.addEventListener('keydown',key)
    return () => window.removeEventListener('keydown',key)
  },[canCompare])
  const original = image && <BlurredPrivacyImage previewUrl={image.origUrl} alt="Ảnh gốc do người nhặt gửi"
    isBlurred={false} renew={() => photoUrl(item.id,image.id,'orig')} />
  const evidence = proof && claim && <BlurredPrivacyImage previewUrl={proof.presignedUrl}
    alt="Ảnh chứng minh quyền sở hữu" isBlurred={false} renew={() => evidenceUrl(claim.id,proof.id)} />
  function select(id: string) {
    setSelected(id)
    setEvidenceIndex(0)
    setSeen(new Set([...seen,id]))
    setNotice('')
  }
  if (removed) return <>
    <h1>Đã gỡ tin</h1>
    <p role="status">Tin {item.caseCode} đã được ẩn. Hệ thống đã ghi nhận quyết định của bạn.</p>
    <div className="review-controls">
      <a href={queueUrl}>Về hàng đợi</a>
      <button className="review-tool" onClick={() => setModal('audit')}>Nhật ký kiểm toán</button>
    </div>
    {modal==='audit' && <Audit id={item.id} close={close} />}
  </>
  function handedOver() {
    setItem(current=>({...current,status:'RESOLVED',auditLogCount:current.auditLogCount+1,
      claims:current.claims.map(c=>({...c,status:c.status==='APPROVED' ? 'HANDED_OVER'
        : c.status==='ON_HOLD' ? 'AUTO_CLOSED' : c.status}))}))
    setNotice('Đã bàn giao đồ và thông báo cho hai bên.')
  }
  function update(result: Case) {
    setItem(result)
    setNotice(modal==='approve' ? 'Đã cấp phiếu nhận đồ có hiệu lực trong 72 giờ.'
      : modal==='reject' ? 'Đã từ chối yêu cầu và thông báo cho người gửi.' : 'Đã gửi câu hỏi cho người nộp yêu cầu.')
    close()
  }
  return <>
    <div className="review-head">
      <a href={queueUrl}><ArrowLeft size={16} aria-hidden="true" />Hàng đợi</a>
      <code>{item.caseCode}</code>
      <h1 title={item.title}>{item.title}</h1>
      <span>{reportLabel(item.status,'FOUND')}</span>
      <button className="review-tool" onClick={() => setModal('audit')}>
        <History size={17} aria-hidden="true" />Nhật ký kiểm toán ({item.auditLogCount})</button>
      {item.status!=='REMOVED' && <Removal kind="remove" type="FOUND" name={item.title}
        id={item.id} done={() => setRemoved(true)} />}
    </div>
    <div className="review-desk">
      <section className="review-source">
        <h2>Thông tin người nhặt</h2>
        <ChainOfCustodyStrip type="FOUND" status={item.status} mode={item.handoverMode} />
        <div className="review-original">{original || 'Chưa có ảnh gốc'}</div>
        <div className="review-controls">
          {item.images.length>1 && item.images.map((photo,i) => <button key={photo.id} className="review-tool"
            aria-pressed={i===index} onClick={() => setIndex(i)}>Ảnh {i+1}</button>)}
          {canCompare && <button className="review-tool" onClick={() => setModal('compare')}>
            <Images size={18} aria-hidden="true" />So sánh ảnh <kbd>Z</kbd></button>}
        </div>
        <div className="review-private">
          <strong><LockKeyhole size={16} aria-hidden="true" />Ghi chú bí mật</strong>
          <p>{item.secretVerificationNote || 'Chưa có ghi chú.'}</p>
        </div>
        <dl>{[
          ['Danh mục',item.categoryName],['Mã đã che',item.maskedIdentifier],['Khu vực',item.zoneName],
          ['Nhặt lúc',localTime(item.occurredAt)],['Mô tả',item.publicDescription],['Người nhặt',item.finderName],
          ['Email',item.finderEmail],['Lưu giữ',StatusLabelMap.handover[item.handoverMode]],
          ['Quầy',item.deskName],['Ngăn tủ',item.deskLockerDetail],['Liên hệ',item.finderContactInfo],
          ['Lịch hẹn',item.preferredMeetupNote],
        ].map(([label,value]) => value && <div key={label}><dt>{label}</dt><dd>{value}</dd></div>)}</dl>
      </section>
      <section className="review-proof">
        <h2>Yêu cầu nhận đồ ({item.claims.length})</h2>
        <div className="review-pills" role="group" aria-label="Chọn người gửi">
          {item.claims.map((c,i) => <button key={c.id} aria-pressed={selected===c.id} onClick={() => select(c.id)}>
            {!seen.has(c.id) && <span role="img" aria-label="Chưa xem" />}{i+1}. {c.claimantName}
          </button>)}
        </div>
        {notice && <NoticeBanner tone="teal">{notice}</NoticeBanner>}
        {!claim ? <p>Chưa có yêu cầu nhận đồ.</p> : <>
          <Narrative claim={claim} />
          {proof && <div className="review-evidence">
            <div>{evidence}</div>
            <div className="review-controls">
              {claim.evidencePhotos.length>1 && claim.evidencePhotos.map((photo,i) =>
                <button className="review-tool" aria-pressed={i===evidenceIndex} key={photo.id}
                  onClick={() => setEvidenceIndex(i)}>Bằng chứng {i+1}</button>)}
              {canCompare && <button className="review-tool" onClick={() => setModal('compare')}>
                <ZoomIn size={16} aria-hidden="true" />Phóng to</button>}
            </div>
          </div>}
          {claim.status==='APPROVED' && claim.handoverExpiresAt && <HandoverForm key={claim.id}
            item={{claimId:claim.id,handoverAttempts:claim.handoverAttempts,maxHandoverAttempts:5,
              isHandoverLocked:claim.handoverAttempts>=5,handoverExpiresAt:claim.handoverExpiresAt}}
            onAttempts={count=>setItem(current=>({...current,claims:current.claims.map(c=>
              c.id===claim.id ? {...c,handoverAttempts:count} : c)}))}
            desk={item.handoverMode==='DROPPED_AT_DESK'} done={handedOver} />}
          {claim.status==='APPROVED' && <Removal kind="revoke" name={claim.claimantName} id={claim.id}
            done={result => {
              setItem(result)
              setNotice('Đã thu hồi phê duyệt và vô hiệu hóa mã bàn giao.')
            }} />}
          {canReview(claim) && <div className="review-actions">
            <button className="cf-action review-approve" onClick={() => setModal('approve')}>
              <BadgeCheck size={18} aria-hidden="true" />Phê duyệt trao trả</button>
            <button className="review-tool review-decline" onClick={() => setModal('reject')}>
              <XCircle size={18} aria-hidden="true" />Từ chối</button>
            {claim.status==='PENDING' && <button className="review-tool" onClick={() => setModal('request-info')}>
              <MessageCircleQuestion size={18} aria-hidden="true" />Hỏi thêm bằng chứng</button>}
          </div>}
        </>}
      </section>
    </div>
    {modal==='audit' && <Audit id={item.id} close={close} />}
    {claim && modal==='approve' && <ApprovalDialog item={item} claim={claim} seen={seen} close={close} select={select} update={update} />}
    {modal==='compare' && canCompare && <Compare original={original} evidence={evidence} note={item.secretVerificationNote} close={close} />}
    {claim && (modal==='reject' || modal==='request-info') &&
      <DecisionDialog action={modal} claim={claim} close={close} update={update} />}
  </>
}

export function Workbench({id}: {id:string}) {
  return <main className="review">
    <Load<Case> path={'reports/'+id}>{item => <Desk initial={item} />}</Load>
  </main>
}
