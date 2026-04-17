# 📄 Avecion Edge Demo
## Development Report
---
Created by: Roberto Cerrud  
Project: Avecion Edge App demo  
Date: April 2026  
Version: v0.34

----

## 1. Executive Summary

This project is a structured development effort to validate an **edge-based audio processing and event detection system**, combining on-device capture, filtering, backend inference, and mobile visualization.

Across development, the system evolved from a basic audio capture prototype into a **fully working pipeline with ranked event interpretation and visual replay alignment**.

Key outcomes:

* Stable **end-to-end pipeline**
* Verified **on-device filtering feasibility**
* Functional **backend event interpretation**
* Clear **user-facing visualization layer**

The current version v0.34 represents a **readable and testable prototype**, with defined architecture.

---

## 2. Project Context

The demo was created to answer a core question:

> Can mobile devices capture, filter, and present meaningful audio events in a way that is both technically viable and user-comprehensible?

Context drivers:

* Edge processing (privacy + performance)
* Audio intelligence applications
* Mobile-first interaction
* Investor validation of feasibility

The demo is intentionally:

* focused
* controlled
* non-production

---

## 3. Scope Evolution Across Iterations

@startuml
left to right direction
skinparam shadowing false
skinparam packageStyle rectangle
skinparam defaultTextAlignment center

rectangle "v0.01-v0.10\nFoundation" as P1
rectangle "v0.11-v0.20\nFiltering" as P2
rectangle "v0.21-v0.26\nBackend" as P3
rectangle "v0.27-v0.32\nParsing" as P4
rectangle "v0.33-v0.34\nVisualization" as P5

P1 --> P2
P2 --> P3
P3 --> P4
P4 --> P5
@enduml


### Phase 1 — Foundation (v0.01–v0.10)

* Basic audio capture
* Initial UI scaffolding
* Early recording progress visualization
* Exploration of filtering approaches

### Phase 2 — Filtering & Signal Processing (v0.11–v0.20)

* Evaluation of multiple approaches (native webRTC, DTLN, , ONNX)
* Rejection of overly complex pipelines (DTLN multi-pass)
* Adoption of **Silero VAD (ONNX)** for edge feasibility
* Stabilization of filtering behavior

### Phase 3 — Backend Integration (v0.21–v0.26)

* Backend communication integration
* Raw payload handling
* Initial response presentation (string-based)

### Phase 4 — Structured Interpretation (v0.27–v0.32)

* Introduction of structured parsing (`InferenceResponseParser`)
* Transition from raw text → structured events
* Initial event visualization

### Phase 5 — Visualization & UX Refinement (v0.33–v0.34)

* High-confidence event filtering (v0.33)
* Transition to **Top-N ranking (v0.34)**
* Compact UI redesign
* Accurate waveform marker alignment

---

## 4. Functional Overview (Current State)

### Input

* Microphone capture

### Processing

* On-device voice filtering (Silero VAD running over ONNX runtime)

### Backend

* Event inference processing

### Output

* Ranked event list (Top 3)
* Replay waveform
* Event markers aligned with audio

---

## 5. Technical Architecture

@startuml
left to right direction
skinparam shadowing false
skinparam packageStyle rectangle
skinparam defaultTextAlignment center

rectangle "Audio Capture" as Capture
rectangle "Voice Filter\n(Silero VAD)" as Filter
rectangle "Backend\nInference" as Backend
rectangle "Parser + Presenter" as Presenter
rectangle "UI + Replay\nWaveform + Markers" as UI

Capture --> Filter
Filter --> Backend
Backend --> Presenter
Presenter --> UI
@enduml


### Stack

* .NET MAUI
* Android (primary target)
* ONNX Runtime (mobile)

### Core Modules

* Audio capture layer
* Filtering provider (Silero VAD)
* Backend integration
* Response parser
* Presenter layer
* UI visualization

### Architectural Principle

> “Keep the pipeline stable, evolve interpretation and presentation.”

---

## 6. Implementation Timeline (Key Decisions)

### Major Technical Decisions

#### ❌ DTLN rejected

* Required multi-stage processing
* Not suitable for current architecture

#### ✅ Silero VAD adopted

* ONNX-compatible
* Efficient on mobile
* Good balance of performance and complexity

#### ❌ Raw string parsing rejected

* Not scalable
* Not reliable

#### ✅ Structured parser introduced

* `InferenceResponseParser`
* Enabled ranking and filtering

#### ❌ Duration-based waveform markers

* Obscured visualization

#### ✅ Start-only markers

* Precise and readable

---

## 7. Files Evolution Summary

### Core Files Stabilized Early

* `MainPage`
* `MainPage codebehind`

### Backend Layer Expanded

* `BackendResponsePresenter`
* Parser integration

### UI Layer Extended

* `BackendEventRow`
* `EventMarkedWaveformView`

---

## 8. UI/UX Evolution

### Early

* Raw logs
* Dense information
* Low readability

### Mid

* Structured rows
* More clarity
* Still verbose

### Current (v0.34)

* Top 3 events only
* Minimal fields
* Clean visual hierarchy
* Non-intrusive waveform markers

---

## 9. Testing and Validation Across Iterations

### Functional Validation

* Recording pipeline verified
* Filtering correctness validated
* Backend parsing validated

### Visual Validation

* Event display correctness
* Marker alignment testing

### Deployment Validation

* Android APK generation
* Manual installation tested (Xiaomi Note 13 Pro, POCO X7 Proa and Samsung A15)

---

## 10. Known Issues and Limitations

* No marker interaction yet
* Backend payload assumptions
* Limited device testing
* Manual installation required

---

## 11. Security and Distribution Notes

### Current State

* Signed APK distribution
* Private testing only

### Installation Constraints

* Requires sideload permission
* Not Play Store distributed

### Future Path

* UI Minimalization
* Play internal testing
* Controlled distribution

---

### Key Milestones

* v0.10 → capture stable
* v0.20 → filtering stable
* v0.30 → backend structured
* v0.34 → visualization refined

---

## 14. Next Steps

### Technical

* Interactive markers (tap → jump)
* Marker timing precision tuning
* Backend resilience improvements

### UX

* Layout polish
* Adaptive UI scaling
* Optional detailed mode

### Product

* Play Store internal testing
* Demo packaging

---

## 15. Appendix
### 15.1 Glossary:

### **ONNX (Open Neural Network Exchange)**
A standard format for machine learning models that allows them to run across different platforms.
In this project: Used to run voice filtering models directly on the mobile device.

### **VAD (Voice Activity Detection)**
A technique used to detect when speech is present in an audio signal.
In this project: Helps isolate relevant sound segments before sending data for inference.

### **Silero VAD**
A lightweight, high-performance VAD model compatible with ONNX.
In this project: Selected as the main filtering approach due to efficiency and mobile compatibility.

### **Edge Processing**
Running computation directly on the device instead of sending data to the cloud.
In this project: Ensures privacy and reduces latency.

### **Inference**
The process of using a trained model to interpret data and produce results.
In this project: The backend analyzes audio to detect and classify events.

### **Waveform**
A visual representation of audio signal amplitude over time.
In this project: Used to display recorded audio and align detected events visually.

### **Event Markers**
Visual indicators placed on the waveform showing when detected events occur.
In this project: Helps users correlate audio playback with detected events.

### **Top-N Ranking**
A method of selecting the most relevant results based on confidence scores.
In this project: Only the top 3 detected events are displayed to improve clarity.