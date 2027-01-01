import React from 'react'
import { SuitePendingStage, useSuiteChrome } from './suiteMotion.jsx'
import './wmsMotion.css'

// Mounted only with the authenticated native shell: the ref exists when the hook binds.
export function WmsMotionFrame({children}) {
  const motionRoot = useSuiteChrome()
  return <div className="vsky-shell wms-motion-shell" data-suite-motion-root="" ref={motionRoot}>{children}</div>
}
export function WmsPending(props) {
  return <SuitePendingStage brand="MiniWMS" {...props} className="wms-pending" />
}
