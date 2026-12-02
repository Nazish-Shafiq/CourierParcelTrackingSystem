import { useEffect, useRef, useState } from 'react'
import { Bot, MessageCircle, Send, Sparkles, X } from 'lucide-react'
import { sendChatbotMessage } from '../../services/chatbotService'
import '../../style/components/chatbot-widget.css'

function createMessage(role, text, isError = false) {
  return {
    id: `${Date.now()}-${Math.random().toString(36).slice(2)}`,
    role,
    text,
    createdAt: new Date(),
    isError,
  }
}

function ChatbotWidget() {
  const [isOpen, setIsOpen] = useState(false)
  const [input, setInput] = useState('')
  const [isSending, setIsSending] = useState(false)
  const [messages, setMessages] = useState(() => [
    createMessage(
      'assistant',
      "Hi! I'm your Courier AI Assistant. I can help with parcel tracking, deliveries, and courier services. What can I help you with?",
    ),
  ])
  const messagesEndRef = useRef(null)
  const sendingRef = useRef(false)

  useEffect(() => {
    if (isOpen) {
      messagesEndRef.current?.scrollIntoView({ behavior: 'smooth', block: 'end' })
    }
  }, [isOpen, isSending, messages])

  async function handleSubmit(event) {
    event.preventDefault()
    const message = input.trim()
    if (!message || sendingRef.current) return

    sendingRef.current = true
    setIsSending(true)
    setInput('')
    setMessages((currentMessages) => [
      ...currentMessages,
      createMessage('user', message),
    ])

    try {
      const reply = await sendChatbotMessage(message)
      setMessages((currentMessages) => [
        ...currentMessages,
        createMessage('assistant', reply),
      ])
    } catch {
      setMessages((currentMessages) => [
        ...currentMessages,
        createMessage(
          'assistant',
          "Sorry, I couldn't get a response just now. Please try again in a moment.",
          true,
        ),
      ])
    } finally {
      sendingRef.current = false
      setIsSending(false)
    }
  }

  function handleInputKeyDown(event) {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault()
      event.currentTarget.form?.requestSubmit()
    }
  }

  return (
    <div className="courier-chatbot">
      {isOpen && (
        <section
          aria-labelledby="courier-chatbot-title"
          aria-modal="false"
          className="courier-chatbot__panel"
          id="courier-chatbot-panel"
          role="dialog"
        >
          <header className="courier-chatbot__header">
            <span className="courier-chatbot__header-icon">
              <Bot aria-hidden="true" size={21} />
            </span>
            <div className="courier-chatbot__header-copy">
              <h2 className="courier-chatbot__title" id="courier-chatbot-title">
                Courier AI Assistant
              </h2>
              <span className="courier-chatbot__status">
                <span aria-hidden="true" className="courier-chatbot__status-dot" />
                Here to help
              </span>
            </div>
            <button
              aria-label="Close chat"
              className="courier-chatbot__close"
              onClick={() => setIsOpen(false)}
              type="button"
            >
              <X aria-hidden="true" size={19} />
            </button>
          </header>

          <div
            aria-live="polite"
            className="courier-chatbot__messages"
            role="log"
          >
            {messages.map((message) => (
              <div
                className={`courier-chatbot__message courier-chatbot__message--${message.role}${message.isError ? ' courier-chatbot__message--error' : ''}`}
                key={message.id}
              >
                {message.role === 'assistant' && (
                  <span aria-hidden="true" className="courier-chatbot__message-avatar">
                    <Sparkles size={14} />
                  </span>
                )}
                <div className="courier-chatbot__message-content">
                  <p>{message.text}</p>
                  <time dateTime={message.createdAt.toISOString()}>
                    {message.createdAt.toLocaleTimeString([], {
                      hour: 'numeric',
                      minute: '2-digit',
                    })}
                  </time>
                </div>
              </div>
            ))}
            {isSending && (
              <div
                aria-label="Courier AI Assistant is typing"
                className="courier-chatbot__typing"
                role="status"
              >
                <span aria-hidden="true" />
                <span aria-hidden="true" />
                <span aria-hidden="true" />
              </div>
            )}
            <div ref={messagesEndRef} />
          </div>

          <form className="courier-chatbot__composer" onSubmit={handleSubmit}>
            <label className="courier-chatbot__sr-only" htmlFor="courier-chatbot-input">
              Your message
            </label>
            <textarea
              className="courier-chatbot__input"
              id="courier-chatbot-input"
              onChange={(event) => setInput(event.target.value)}
              onKeyDown={handleInputKeyDown}
              placeholder="Ask about a parcel or delivery..."
              rows={1}
              value={input}
            />
            <button
              aria-label="Send message"
              className="courier-chatbot__send"
              disabled={!input.trim() || isSending}
              type="submit"
            >
              <Send aria-hidden="true" size={17} />
            </button>
            <span className="courier-chatbot__hint">Enter to send · Shift + Enter for a new line</span>
          </form>
        </section>
      )}

      <button
        aria-controls={isOpen ? 'courier-chatbot-panel' : undefined}
        aria-expanded={isOpen}
        aria-label={isOpen ? 'Close Courier AI Assistant' : 'Open Courier AI Assistant'}
        className={`courier-chatbot__toggle${isOpen ? ' courier-chatbot__toggle--open' : ''}`}
        onClick={() => setIsOpen((open) => !open)}
        type="button"
      >
        {isOpen
          ? <X aria-hidden="true" size={24} />
          : <MessageCircle aria-hidden="true" size={24} />}
      </button>
    </div>
  )
}

export default ChatbotWidget
