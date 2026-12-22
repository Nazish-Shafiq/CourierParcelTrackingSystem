import { lazy, Suspense, useEffect, useRef, useState } from 'react'
import {
  Bot,
  Check,
  Copy,
  History,
  Maximize2,
  Minus,
  Plus,
  RotateCcw,
  Send,
  Sparkles,
  Trash2,
  X,
} from 'lucide-react'
import {
  deleteChatConversation,
  getChatConversationMessages,
  getChatConversations,
  sendChatbotMessage,
} from '../../services/chatbotService'
import '../../style/components/chatbot-widget.css'

const ChatbotMarkdownMessage = lazy(() => import('./ChatbotMarkdownMessage'))

function createMessage(
  role,
  text,
  isError = false,
  createdAt = new Date(),
  canRetry = false,
) {
  return {
    id: `${Date.now()}-${Math.random().toString(36).slice(2)}`,
    role,
    text,
    createdAt,
    isError,
    canRetry,
  }
}

function createWelcomeMessage() {
  return {
    ...createMessage(
      'assistant',
      "Welcome! I'm your Courier AI Assistant. I can help you track parcels, understand delivery updates, and find courier service information. What would you like help with?",
    ),
    isWelcome: true,
  }
}

function mapHistoryMessage(message) {
  return {
    id: message.messageId,
    role: message.role,
    text: message.content,
    createdAt: new Date(message.createdAt),
    isError: false,
    canRetry: false,
    isWelcome: false,
  }
}

function ChatbotWidget() {
  const [isOpen, setIsOpen] = useState(false)
  const [isMinimized, setIsMinimized] = useState(false)
  const [input, setInput] = useState('')
  const [isSending, setIsSending] = useState(false)
  const [isLoadingHistory, setIsLoadingHistory] = useState(false)
  const [isLoadingMessages, setIsLoadingMessages] = useState(false)
  const [isHistoryVisible, setIsHistoryVisible] = useState(false)
  const [historyError, setHistoryError] = useState('')
  const [conversations, setConversations] = useState([])
  const [conversationId, setConversationId] = useState(null)
  const [messages, setMessages] = useState(() => [createWelcomeMessage()])
  const messagesEndRef = useRef(null)
  const inputRef = useRef(null)
  const sendingRef = useRef(false)
  const [copyFeedback, setCopyFeedback] = useState(null)
  const suggestedQuestions = [
    'How do I track a parcel?',
    'What does “In Transit” mean?',
    'How can I check a delivery status?',
  ]

  useEffect(() => {
    if (!isOpen) return undefined

    let isCurrent = true
    setIsLoadingHistory(true)
    setHistoryError('')
    getChatConversations()
      .then((items) => {
        if (isCurrent) setConversations(items)
      })
      .catch(() => {
        if (isCurrent) setHistoryError('Could not load your conversations.')
      })
      .finally(() => {
        if (isCurrent) setIsLoadingHistory(false)
      })

    return () => {
      isCurrent = false
    }
  }, [isOpen])

  useEffect(() => {
    if (isOpen) {
      messagesEndRef.current?.scrollIntoView({ behavior: 'smooth', block: 'end' })
    }
  }, [isOpen, isSending, isLoadingMessages, messages])

  useEffect(() => {
    if (isOpen) inputRef.current?.focus()
  }, [isOpen])

  useEffect(() => {
    const textarea = inputRef.current
    if (!textarea) return

    textarea.style.height = 'auto'
    textarea.style.height = `${Math.min(textarea.scrollHeight, 120)}px`
    textarea.style.overflowY = textarea.scrollHeight > 120 ? 'auto' : 'hidden'
  }, [input])

  async function refreshConversations() {
    try {
      const items = await getChatConversations()
      setConversations(items)
      setHistoryError('')
    } catch {
      setHistoryError('Could not refresh your conversations.')
    }
  }

  function handleNewChat() {
    if (sendingRef.current || isLoadingMessages) return

    setConversationId(null)
    setMessages([createWelcomeMessage()])
    setInput('')
    setHistoryError('')
    setIsHistoryVisible(false)
    setCopyFeedback(null)
  }

  function handleToggleChat() {
    setIsOpen(!isOpen)
    setIsMinimized(false)
  }

  function handleCloseChat() {
    setIsOpen(false)
    setIsMinimized(false)
  }

  function handleSuggestedQuestion(question) {
    setInput(question)
    inputRef.current?.focus()
  }

  async function handleOpenConversation(conversation) {
    if (sendingRef.current || isLoadingMessages) return

    setIsLoadingMessages(true)
    setHistoryError('')
    try {
      const history = await getChatConversationMessages(conversation.conversationId)
      setConversationId(conversation.conversationId)
      setMessages(history.map(mapHistoryMessage))
      setIsHistoryVisible(false)
      setCopyFeedback(null)
    } catch {
      setHistoryError('Could not open this conversation. Please try again.')
    } finally {
      setIsLoadingMessages(false)
    }
  }

  async function handleDeleteConversation(event, id) {
    event.stopPropagation()
    if (sendingRef.current || isLoadingMessages) return

    try {
      await deleteChatConversation(id)
      setConversations((current) =>
        current.filter((conversation) => conversation.conversationId !== id),
      )
      if (conversationId === id) handleNewChat()
      setHistoryError('')
    } catch {
      setHistoryError('Could not delete this conversation. Please try again.')
    }
  }

  async function sendMessage(message) {
    if (!message || sendingRef.current || isLoadingMessages) return

    sendingRef.current = true
    setIsSending(true)
    setInput('')
    setMessages((currentMessages) => [
      ...currentMessages,
      createMessage('user', message),
    ])

    try {
      const result = await sendChatbotMessage(message, conversationId)
      setConversationId(result.conversationId)
      setMessages((currentMessages) => [
        ...currentMessages,
        createMessage('assistant', result.reply),
      ])
      await refreshConversations()
    } catch (error) {
      if (error?.status === 404 && error.message === 'Conversation not found.') {
        setConversationId(null)
        setMessages([
          createWelcomeMessage(),
          createMessage(
            'assistant',
            'This conversation is no longer available. Please start a new chat.',
            true,
          ),
        ])
        setIsHistoryVisible(false)
        setCopyFeedback(null)
      } else {
        if (Number.isInteger(error?.conversationId)) {
          setConversationId(error.conversationId)
        }
        const serverErrorMessage =
          Number.isInteger(error?.status) &&
          error.status >= 500 &&
          typeof error.message === 'string' &&
          error.message.trim()
            ? error.message.trim()
            : "Sorry, I couldn't get a response just now. Please try again in a moment."
        const canRetry = !Number.isInteger(error?.status) || error.status >= 500
        setMessages((currentMessages) => [
          ...currentMessages,
          createMessage(
            'assistant',
            error?.status === 400
              ? error.message
              : serverErrorMessage,
            true,
            new Date(),
            canRetry,
          ),
        ])
      }
      await refreshConversations()
    } finally {
      sendingRef.current = false
      setIsSending(false)
    }
  }

  async function handleSubmit(event) {
    event.preventDefault()
    const message = input.trim()
    if (!message || sendingRef.current || isLoadingMessages) return

    setInput('')
    await sendMessage(message)
  }

  async function handleCopyMessage(message) {
    try {
      if (!navigator.clipboard?.writeText) {
        throw new Error('Clipboard access is unavailable.')
      }

      await navigator.clipboard.writeText(message.text)
      setCopyFeedback({ messageId: message.id, copied: true })
    } catch {
      setCopyFeedback({ messageId: message.id, copied: false })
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
          className={`courier-chatbot__panel${isMinimized ? ' courier-chatbot__panel--minimized' : ''}`}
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
                Online · ready to help
              </span>
            </div>
            <button
              aria-label="Start a new chat"
              className="courier-chatbot__header-action"
              disabled={isSending || isLoadingMessages}
              onClick={handleNewChat}
              title="New chat"
              type="button"
            >
              <Plus aria-hidden="true" size={18} />
            </button>
            <button
              aria-label="Toggle conversation history"
              aria-expanded={isHistoryVisible}
              className="courier-chatbot__header-action courier-chatbot__history-toggle"
              onClick={() => setIsHistoryVisible((visible) => !visible)}
              title="Conversation history"
              type="button"
            >
              <History aria-hidden="true" size={18} />
            </button>
            <button
              aria-label={isMinimized ? 'Restore chat' : 'Minimize chat'}
              className="courier-chatbot__header-action"
              onClick={() => setIsMinimized((minimized) => !minimized)}
              title={isMinimized ? 'Restore chat' : 'Minimize chat'}
              type="button"
            >
              {isMinimized
                ? <Maximize2 aria-hidden="true" size={17} />
                : <Minus aria-hidden="true" size={18} />}
            </button>
            <button
              aria-label="Close chat"
              className="courier-chatbot__close"
              onClick={handleCloseChat}
              type="button"
            >
              <X aria-hidden="true" size={19} />
            </button>
          </header>

          <div className={`courier-chatbot__layout${isHistoryVisible ? ' courier-chatbot__layout--history-visible' : ''}`}>
            <aside aria-label="Conversation history" className="courier-chatbot__history">
              <div className="courier-chatbot__history-heading">
                <h3>Conversations</h3>
                <button
                  aria-label="Start a new chat"
                  className="courier-chatbot__new-chat"
                  disabled={isSending || isLoadingMessages}
                  onClick={handleNewChat}
                  type="button"
                >
                  <Plus aria-hidden="true" size={15} />
                  New chat
                </button>
              </div>
              {historyError && (
                <p className="courier-chatbot__history-error" role="alert">
                  {historyError}
                </p>
              )}
              <div aria-busy={isLoadingHistory} className="courier-chatbot__conversation-list">
                {isLoadingHistory && (
                  <p className="courier-chatbot__history-empty">Loading chats…</p>
                )}
                {!isLoadingHistory && conversations.length === 0 && !historyError && (
                  <p className="courier-chatbot__history-empty">
                    Your previous chats will appear here.
                  </p>
                )}
                {conversations.map((conversation) => (
                  <div
                    className={`courier-chatbot__conversation${conversation.conversationId === conversationId ? ' courier-chatbot__conversation--active' : ''}`}
                    key={conversation.conversationId}
                  >
                    <button
                      aria-current={conversation.conversationId === conversationId ? 'page' : undefined}
                      className="courier-chatbot__conversation-open"
                      disabled={isLoadingMessages || isSending}
                      onClick={() => handleOpenConversation(conversation)}
                      type="button"
                    >
                      <span>{conversation.title || 'New conversation'}</span>
                      <time dateTime={conversation.lastMessageAt || conversation.createdAt}>
                        {new Date(conversation.lastMessageAt || conversation.createdAt)
                          .toLocaleDateString([], { month: 'short', day: 'numeric' })}
                      </time>
                    </button>
                    <button
                      aria-label={`Delete ${conversation.title || 'conversation'}`}
                      className="courier-chatbot__conversation-delete"
                      disabled={isSending || isLoadingMessages}
                      onClick={(event) => handleDeleteConversation(
                        event,
                        conversation.conversationId,
                      )}
                      title="Delete conversation"
                      type="button"
                    >
                      <Trash2 aria-hidden="true" size={14} />
                    </button>
                  </div>
                ))}
              </div>
            </aside>

            <main className="courier-chatbot__main">
              <div
                aria-live="polite"
                aria-busy={isLoadingMessages}
                className="courier-chatbot__messages"
                role="log"
              >
                {isLoadingMessages && (
                  <p className="courier-chatbot__history-empty">Loading messages…</p>
                )}
                {messages.map((message, index) => (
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
                      <div className="courier-chatbot__message-meta">
                        <span className="courier-chatbot__message-author">
                          {message.role === 'user' ? 'You' : 'Courier AI Assistant'}
                        </span>
                        <time dateTime={message.createdAt.toISOString()}>
                          {message.createdAt.toLocaleTimeString([], {
                            hour: 'numeric',
                            minute: '2-digit',
                          })}
                        </time>
                      </div>
                      <div className="courier-chatbot__markdown">
                        <Suspense
                          fallback={(
                            <p
                              aria-label="Formatting response"
                              className="courier-chatbot__markdown-loading"
                              role="status"
                            >
                              Preparing response…
                            </p>
                          )}
                        >
                          <ChatbotMarkdownMessage text={message.text} />
                        </Suspense>
                      </div>
                      {message.isWelcome && messages.length === 1 && (
                        <div
                          aria-label="Suggested questions"
                          className="courier-chatbot__suggestions"
                        >
                          <span className="courier-chatbot__suggestions-label">
                            Try asking
                          </span>
                          {suggestedQuestions.map((question) => (
                            <button
                              className="courier-chatbot__suggestion"
                              key={question}
                              onClick={() => handleSuggestedQuestion(question)}
                              type="button"
                            >
                              {question}
                            </button>
                          ))}
                        </div>
                      )}
                      {message.role === 'assistant' && !message.isError && (
                        <div className="courier-chatbot__message-actions">
                          <button
                            aria-label={
                              copyFeedback?.messageId === message.id
                                ? copyFeedback.copied
                                  ? 'Response copied'
                                  : 'Copy failed'
                                : 'Copy response'
                            }
                            className="courier-chatbot__message-action"
                            onClick={() => handleCopyMessage(message)}
                            title={
                              copyFeedback?.messageId === message.id
                                ? copyFeedback.copied
                                  ? 'Copied to clipboard'
                                  : 'Clipboard access is unavailable'
                                : 'Copy response'
                            }
                            type="button"
                          >
                            {copyFeedback?.messageId === message.id &&
                            copyFeedback.copied
                              ? <Check aria-hidden="true" size={14} />
                              : <Copy aria-hidden="true" size={14} />}
                            <span>
                              {copyFeedback?.messageId === message.id &&
                              copyFeedback.copied
                                ? 'Copied'
                                : copyFeedback?.messageId === message.id
                                  ? 'Copy failed'
                                  : 'Copy'}
                            </span>
                          </button>
                        </div>
                      )}
                      {message.isError && message.canRetry &&
                        messages[index - 1]?.role === 'user' && (
                          <div className="courier-chatbot__message-actions">
                            <button
                              className="courier-chatbot__message-action"
                              disabled={isSending || isLoadingMessages}
                              onClick={() => sendMessage(messages[index - 1].text)}
                              type="button"
                            >
                              <RotateCcw aria-hidden="true" size={14} />
                              <span>Try again</span>
                            </button>
                          </div>
                        )}
                    </div>
                  </div>
                ))}
                {isSending && (
                  <div className="courier-chatbot__typing-row">
                    <span aria-hidden="true" className="courier-chatbot__message-avatar">
                      <Sparkles size={14} />
                    </span>
                    <div
                      aria-label="Courier AI Assistant is typing"
                      className="courier-chatbot__typing"
                      role="status"
                    >
                      <span aria-hidden="true" />
                      <span aria-hidden="true" />
                      <span aria-hidden="true" />
                      <span className="courier-chatbot__typing-label">Thinking</span>
                    </div>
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
                  disabled={isSending || isLoadingMessages}
                  onChange={(event) => setInput(event.target.value)}
                  onKeyDown={handleInputKeyDown}
                  placeholder="Ask about a parcel or delivery..."
                  ref={inputRef}
                  rows={1}
                  value={input}
                />
                <button
                  aria-label="Send message"
                  className="courier-chatbot__send"
                  disabled={!input.trim() || isSending || isLoadingMessages}
                  type="submit"
                >
                  <Send aria-hidden="true" size={17} />
                </button>
                <span className="courier-chatbot__hint">Enter to send · Shift + Enter for a new line</span>
              </form>
            </main>
          </div>
        </section>
      )}

      <button
        aria-controls={isOpen ? 'courier-chatbot-panel' : undefined}
        aria-expanded={isOpen}
        aria-label={isOpen ? 'Close AI Assistant' : 'Open AI Assistant'}
        className={`courier-chatbot__toggle${isOpen ? ' courier-chatbot__toggle--open' : ''}`}
        data-tooltip={isOpen ? 'Close AI Assistant' : 'Chat with AI Assistant'}
        onClick={handleToggleChat}
        title={isOpen ? 'Close AI Assistant' : 'Chat with AI Assistant'}
        type="button"
      >
        <span className="courier-chatbot__toggle-icon">
          {isOpen
            ? <X aria-hidden="true" size={20} />
            : <Bot aria-hidden="true" size={21} />}
        </span>
        <span className="courier-chatbot__toggle-label">
          {isOpen ? 'Close' : 'AI Assistant'}
        </span>
        <span aria-hidden="true" className="courier-chatbot__toggle-online" />
      </button>
    </div>
  )
}

export default ChatbotWidget
