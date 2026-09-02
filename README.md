# Learning Numbers

An interactive Android educational game designed to support early numeracy learning for children aged 4–6 through a multisensory Visual, Auditory, and Kinesthetic (VAK) approach.

> Undergraduate Thesis Project — Individual Project

## Overview

Learning Numbers is an educational game developed with Unity 2D to help young children recognize numbers and practice basic numeracy through interactive activities.

The game combines visual, auditory, and kinesthetic interactions instead of relying solely on conventional touch-based learning. It was designed to provide a simple and engaging learning experience that can be used independently or with teacher guidance.

## Features

The application consists of four main learning activities:

### 1. Learning Numbers
Introduces numbers 1–10 through visual representations, object illustrations, audio pronunciation, and interactive navigation.

### 2. Tracing Numbers
Allows children to trace number shapes using touch input. The system detects the sequence of tracing checkpoints and provides visual and audio feedback.

### 3. Matching Numbers
Children match number cards with groups of objects representing the corresponding quantity through drag-and-drop interaction.

### 4. Monkey Walk Quiz
An interactive number recognition quiz featuring a monkey character. Children answer questions by speaking the requested number.

The module integrates speech recognition with gameplay, allowing the system to process spoken answers and determine whether they match the expected number.

## Speech Recognition

The speech interaction is implemented using:

- Android SpeechRecognizer API
- Unity speech-to-text plugin
- C#

The recognition flow is:

`Child's Speech → Android SpeechRecognizer → Speech-to-Text Result → Number Mapping → Answer Validation → Game Feedback`

The system also includes a word-to-number mapping mechanism to handle common speech recognition variations in Indonesian number pronunciation.

The speech recognition feature is designed to work on-device without requiring an internet connection during gameplay.

## Technical Implementation

The project was developed independently using:

- **Unity 2D**
- **C#**
- **Android**
- **Android SpeechRecognizer API**
- **UnitySpeechToText**
- **TextMeshPro**

The application is structured into separate scenes and gameplay modules. Each learning activity has its own game logic for handling user input, gameplay flow, validation, feedback, and progression.

## My Role

This was an individual project developed as part of my undergraduate thesis.

I handled the complete development process, including:

- Game Design
- Game Design Document (GDD)
- UI Implementation
- Gameplay Programming
- C# Scripting
- Touch Interaction
- Speech Recognition Integration
- Audio Integration
- Asset Integration and Adaptation
- Testing
- Debugging
- Android Build & Deployment
- Documentation

## Testing & Evaluation

The application was evaluated using several testing methods.

### Blackbox Testing

12 functional test scenarios were conducted across the application's main pages and learning activities.

**Result: 12/12 scenarios passed.**

### Usability Testing

System Usability Scale (SUS) was conducted with 5 adult respondents consisting of teachers and a school principal from three PAUD institutions.

**SUS Score: 83.5 — Good**

### Children's Evaluation

A Smileyometer evaluation was conducted with **20 children aged 4–6 years**.

**Average Score: 4.40 / 5 — Very Good**

### Speech Recognition Testing

The speech recognition module was evaluated using Word Error Rate (WER).

- Reference words: 50
- Substitution: 0
- Deletion: 11
- Insertion: 0
- **WER: 22%**

The WER test was conducted under controlled conditions using an adult speaker. Therefore, the result should not be interpreted as a direct measurement of speech recognition accuracy for children's voices.

## Development Approach

The project was developed using the **ADDIE development model**:

1. **Analysis**
2. **Design**
3. **Development**
4. **Implementation**
5. **Evaluation**

Development was performed iteratively, including revisions to the tracing mechanism, microphone and speech recognition integration, and the content of the learning activities.

## Platform

- **Platform:** Android
- **Minimum Android Version:** Android 10
- **Orientation:** Landscape
- **Mode:** Single Player
- **Number Range:** 1–10
- **Internet Requirement:** Offline during gameplay

## Project Structure

The repository contains the Unity project source code, including:

- `Assets/` — Game assets, scenes, scripts, UI, audio, and other project resources
- `Packages/` — Unity package configuration
- `ProjectSettings/` — Unity project configuration

Generated Unity folders and local build/signing files are excluded through `.gitignore`.

## Project Status

**Completed**

The final application was successfully built as an Android APK and implemented with all four learning activities and speech recognition functionality.

## Notes

This project was developed as an educational game research and development project. The evaluation results were obtained within a limited research scope and should not be interpreted as evidence of general learning effectiveness.

## Author
## Copyright

Copyright © 2026 Wisnu Arya Pradipta and Sheila Nurul Huda, S.Kom., M.Cs.

This project is an undergraduate thesis project developed by Wisnu Arya Pradipta.
The copyright is jointly held by the individuals stated above.
