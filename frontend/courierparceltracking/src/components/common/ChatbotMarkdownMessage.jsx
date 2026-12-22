import ReactMarkdown from 'react-markdown'
import remarkGfm from 'remark-gfm'

function getSafeMarkdownLink(href) {
  if (typeof href !== 'string') return null

  try {
    const url = new URL(href, window.location.href)
    if (!['http:', 'https:', 'mailto:'].includes(url.protocol)) return null

    return {
      href: url.href,
      isExternal: ['http:', 'https:'].includes(url.protocol) &&
        url.origin !== window.location.origin,
    }
  } catch {
    return null
  }
}

const markdownComponents = {
  a({ href, children }) {
    const link = getSafeMarkdownLink(href)
    if (!link) return <>{children}</>

    return (
      <a
        href={link.href}
        rel={link.isExternal ? 'noopener noreferrer' : undefined}
        target={link.isExternal ? '_blank' : undefined}
      >
        {children}
      </a>
    )
  },
  table({ children }) {
    return (
      <div className="courier-chatbot__table-wrap">
        <table>{children}</table>
      </div>
    )
  },
}

function ChatbotMarkdownMessage({ text }) {
  return (
    <ReactMarkdown
      components={markdownComponents}
      remarkPlugins={[remarkGfm]}
    >
      {text}
    </ReactMarkdown>
  )
}

export default ChatbotMarkdownMessage
