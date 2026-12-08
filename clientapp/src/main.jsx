import React from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import App from './App.jsx'
import './styles.css'

if (window.location.hash && window.location.hash.startsWith('#/')) {
  const cleanTarget = window.location.hash.slice(1)
  window.history.replaceState(null, '', cleanTarget)
}

createRoot(document.getElementById('root')).render(
  <BrowserRouter><App /></BrowserRouter>
)
