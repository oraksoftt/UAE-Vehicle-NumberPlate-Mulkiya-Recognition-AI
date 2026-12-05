
import { useState } from 'react'
import { BrowserRouter, Routes, Route, Link } from 'react-router-dom'

import Dashboard from './pages/Dashboard'
import Testing from './pages/Testing'

import heroImg from './assets/hero.png'
import reactLogo from './assets/react.svg'
import viteLogo from './assets/vite.svg'
import './App.css'

function Home() {
  const [count, setCount] = useState(0)

  return (
    <>
      <section id="center">
        <div className="hero">
          <img src={heroImg} className="base" width="170" height="179" alt="" />
          <img src={reactLogo} className="framework" alt="React logo" />
          <img src={viteLogo} className="vite" alt="Vite logo" />
        </div>

        <div>
          <h1>Welcome</h1>
          <p>Run Document LLM</p>
        </div>

        <button
          type="button"
          className="counter"
          onClick={() => setCount(count + 1)}
        >
          Count is {count}
        </button>
      </section>

      <div className="ticks"></div>

      <section id="next-steps">
        <div id="docs">
          <h2>Dashboard</h2>

          <ul>
            <li>
              <Link to="/dashboard">
                <img className="logo" src={viteLogo} alt="" />
                Dashboard
              </Link>
            </li>

            <li>
              <Link to="/testing">
                <img className="button-icon" src={reactLogo} alt="" />
                Testing
              </Link>
            </li>
          </ul>
        </div>
      </section>
    </>
  )
}

function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<Home />} />
        <Route path="/dashboard" element={<Dashboard />} />
        <Route path="/testing" element={<Testing />} />
      </Routes>
    </BrowserRouter>
  )
}

export default App
