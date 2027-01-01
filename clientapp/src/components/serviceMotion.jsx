import React from 'react'
import { SuitePendingStage } from './suiteMotion.jsx'
import './serviceMotion.css'
export function ServicePending(props) {
  return <SuitePendingStage brand="MiniService" {...props} className="service-pending" />
}
