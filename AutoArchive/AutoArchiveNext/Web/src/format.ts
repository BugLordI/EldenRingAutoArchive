import type { Backup, Kind } from './bridge'
import type { IconName } from './icons'

const pad = (value: number) => String(value).padStart(2, '0')
const calendarDay = (date: Date) => [date.getFullYear(), pad(date.getMonth()+1), pad(date.getDate())].join('-')

export const day = (record: Backup) => record.time.slice(0, 10)
export const stamp = (record: Backup) => record.time.slice(11, 19)
export const label = (record: Backup) => record.note || record.kind + '备份'
export const source: Record<Kind,IconName> = { 手动: 'save', 定时: 'clock', 快捷: 'lightning' }
export const duration = (seconds: number) => seconds % 60 ? seconds + ' 秒' : seconds / 60 + ' 分钟'
export const countdown = (seconds: number) => pad(Math.floor(seconds / 60)) + ':' + pad(seconds % 60)

export function when(record: Backup, brief = false) {
  const current = new Date()
  const date = day(record)
  if (date === calendarDay(current)) return '今天'
  current.setDate(current.getDate()-1)
  if (date === calendarDay(current)) return '昨天'
  const month = Number(date.slice(5,7)), dayOfMonth = Number(date.slice(8,10))
  return brief ? month + '/' + dayOfMonth : month + ' 月 ' + dayOfMonth + ' 日'
}

export function size(bytes: number) {
  if (bytes < 1024) return bytes + ' B'
  const unit = Math.min(3, Math.floor(Math.log(bytes) / Math.log(1024)))
  return (bytes / 1024 ** unit).toFixed(1) + [' B',' KB',' MB',' GB'][unit]
}

export function matches(record: Backup, query: string) {
  return !query || [record.note, record.kind + '备份', day(record), stamp(record), when(record)]
    .some(value => value.toLocaleLowerCase().includes(query.trim().toLocaleLowerCase()))
}
