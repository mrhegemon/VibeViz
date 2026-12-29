import XCTest

final class VibeVisionUITests: XCTestCase {
    @MainActor
    func testRoomControls() {
        continueAfterFailure = false
        let app = XCUIApplication()
        app.launch()
        let toggle = app.buttons["toggleRoom"]
        XCTAssertTrue(toggle.waitForExistence(timeout: 15))
        // The soundtrack can be muted before entering a mixed space.
        app.buttons["Mute demo music"].tap()
        XCTAssertTrue(app.buttons["Unmute demo music"].waitForExistence(timeout: 5))
        toggle.tap()

        let place = app.buttons["placeChandelier"]
        let move = app.buttons["moveChandelier"]
        XCTAssertTrue(place.waitForExistence(timeout: 15))
        XCTAssertTrue(app.buttons["Unmute demo music"].exists)
        app.buttons["Unmute demo music"].tap()
        XCTAssertTrue(app.buttons["Medium"].isSelected)
        app.buttons["Large"].tap()
        XCTAssertTrue(app.buttons["Large"].isSelected)
        app.buttons["explainEffect"].tap()
        let explanation = app.staticTexts["effectExplanation"]
        XCTAssertTrue(explanation.waitForExistence(timeout: 5))
        XCTAssertTrue(explanation.label.contains("ribbons"))
        app.buttons["Prism Fractal"].tap()
        XCTAssertTrue(explanation.label.contains("pyramid"))
        app.buttons["Mute demo music"].tap()
        XCTAssertTrue(app.buttons["Unmute demo music"].waitForExistence(timeout: 5))

        place.tap()
        XCTAssertTrue(move.waitForExistence(timeout: 5))
        XCTAssertEqual(app.staticTexts["placementStatus"].label, "Chandelier placed.")
        move.tap()
        XCTAssertTrue(place.waitForExistence(timeout: 5))
        app.buttons["Small"].tap()
        XCTAssertTrue(app.buttons["Small"].isSelected)
        app.buttons["Unmute demo music"].tap()
        XCTAssertTrue(app.buttons["Mute demo music"].waitForExistence(timeout: 5))
        toggle.tap()
        XCTAssertTrue(place.waitForNonExistence(timeout: 10))
        XCTAssertEqual(toggle.label, "Open room")
    }
}
