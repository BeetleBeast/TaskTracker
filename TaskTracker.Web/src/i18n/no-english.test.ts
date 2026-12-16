// Screen text lives in the catalogue (i18n/). This reads every component's markup and fails on text written
// straight into it, which would stay English in the other languages. Text built in scripts is not seen here.
import { parse } from 'svelte/compiler'
import { describe, expect, it } from 'vitest'

const sources = import.meta.glob<string>('../**/*.svelte', { query: '?raw', import: 'default', eager: true })


const SHOWN_ATTRIBUTES = ['title', 'placeholder', 'aria-label', 'alt', 'label']
/** Names that are the same in every language. */
const ALLOWED = /TaskTracker|Android|Ctrl|Esc|Enter|Shift|Outlook(\.com)?|\.ics|https|FREQ=[A-Z;=]+/g
const FRAGMENTS = ['fragment', 'consequent', 'alternate', 'body', 'fallback', 'pending', 'then', 'catch']

// The compiler's tree, read loosely: only `type` and a few fields are looked at.
type Node = { type: string; [key: string]: any }

const hasWords = (text: string) => /[A-Za-z]{2,}/.test(text.replace(ALLOWED, ''))

/** The string literals an expression can put on screen; comparisons and call arguments are not shown. */
function literals(node: Node | null | undefined): string[] {
  if (!node) return []
  switch (node.type) {
    case 'Literal':
      return typeof node.value === 'string' ? [node.value] : []
    case 'TemplateLiteral':
      return [node.quasis.map((q: Node) => q.value.cooked).join(' '), ...node.expressions.flatMap(literals)]
    case 'ConditionalExpression':
      return [...literals(node.consequent), ...literals(node.alternate)]
    case 'LogicalExpression':
      return [...literals(node.left), ...literals(node.right)]
    case 'BinaryExpression':
      return node.operator === '+' ? [...literals(node.left), ...literals(node.right)] : []
    default:
      return []
  }
}

const shownLiterals = (node: Node | undefined) =>
  literals(node).filter((text) => hasWords(text) && /^\s*[A-Z]|\S\s+\S/.test(text.trim()))

function findings(source: string): string[] {
  const found: string[] = []
  const text = (data: string) => hasWords(data) && found.push(data.trim())
  const expression = (node: Node | undefined) => found.push(...shownLiterals(node))

  function visit(node: Node): void {
    if (node.type === 'Fragment') return void node.nodes.forEach(visit)
    if (node.type === 'Text') return void text(node.data)
    if (node.type === 'ExpressionTag') return void expression(node.expression)
    if (node.type === 'RenderTag') return void (node.expression.arguments ?? []).forEach(expression)
    for (const attribute of node.attributes ?? []) {
      if (attribute.type !== 'Attribute' || !SHOWN_ATTRIBUTES.includes(attribute.name) || attribute.value === true) continue
      for (const part of [attribute.value].flat() as Node[]) {
        if (part.type === 'Text') text(part.data)
        else expression(part.expression)
      }
    }
    for (const key of FRAGMENTS) if (node[key]?.type === 'Fragment') visit(node[key])
  }

  visit(parse(source, { modern: true }).fragment as unknown as Node)
  return found
}

describe('no English left in the markup', () => {
  it.each(Object.keys(sources))('%s', (path) => expect(findings(sources[path])).toEqual([]))
})
