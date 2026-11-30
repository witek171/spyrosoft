import { useEffect, useState, type CSSProperties, type RefObject } from 'react'
import { isInPast } from '../../lib/dates'

type Props = {
  containerRef: RefObject<HTMLDivElement | null>
}

function findSlotBox(container: HTMLElement, event: MouseEvent): CSSProperties | null {
  const elements: Element[] = document.elementsFromPoint(event.clientX, event.clientY)
  const topElement: Element | undefined = elements[0]
  const column = elements.find((element) => element.matches('.fc-timegrid-col[data-date]'))
  const slot = elements.find((element) => element.matches('.fc-timegrid-slot-lane[data-time]'))

  if (!column || !slot || !topElement?.closest('.fc-timegrid-body') || topElement.closest('.fc-event')) {
    return null
  }

  const slotStart = new Date(`${column.getAttribute('data-date')}T${slot.getAttribute('data-time')}`)
  if (isInPast(slotStart)) {
    return null
  }

  const base: DOMRect = container.getBoundingClientRect()
  const columnRect: DOMRect = column.getBoundingClientRect()
  const slotRect: DOMRect = slot.getBoundingClientRect()
  return {
    top: slotRect.top - base.top,
    left: columnRect.left - base.left,
    width: columnRect.width,
    height: slotRect.height,
  }
}

export function SlotHoverHighlight({ containerRef }: Props) {
  const [box, setBox] = useState<CSSProperties | null>(null)

  useEffect(() => {
    const container = containerRef.current
    if (!container) {
      return
    }

    const handleMove = (event: MouseEvent): void => setBox(findSlotBox(container, event))
    const clear = (): void => setBox(null)

    container.addEventListener('mousemove', handleMove)
    container.addEventListener('mouseleave', clear)
    container.addEventListener('scroll', clear, true)
    return () => {
      container.removeEventListener('mousemove', handleMove)
      container.removeEventListener('mouseleave', clear)
      container.removeEventListener('scroll', clear, true)
    }
  }, [containerRef])

  return box ? <div className="slot-highlight" style={box} /> : null
}
