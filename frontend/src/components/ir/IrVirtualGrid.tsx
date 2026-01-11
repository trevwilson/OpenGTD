import { forwardRef, type ReactNode } from 'react'
import { VirtuosoGrid } from 'react-virtuoso'

// IMPORTANT: Keep grid components outside the component to prevent remounting
const gridComponents = {
  List: forwardRef<HTMLDivElement, React.HTMLAttributes<HTMLDivElement>>(
    ({ style, children, ...props }, ref) => (
      <div ref={ref} {...props} className="ir-grid" style={{...style, marginTop: 5}}>
        {children}
      </div>
    )
  ),
}

gridComponents.List.displayName = 'VirtuosoGridList'

interface IrVirtualGridProps<T> {
  data: T[]
  itemContent: (index: number, item: T) => ReactNode
  className?: string
}

export function IrVirtualGrid<T>({ data, itemContent, className }: IrVirtualGridProps<T>) {
  return (
    <VirtuosoGrid
      useWindowScroll
      className={className}
      data={data}
      components={gridComponents}
      itemContent={itemContent}
    />
  )
}
