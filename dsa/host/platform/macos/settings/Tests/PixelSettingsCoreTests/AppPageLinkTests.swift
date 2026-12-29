import XCTest
@testable import PixelSettingsCore

/// A task window's App Info opens the Apps page at the app through a link.
final class AppPageLinkTests: XCTestCase {
    func test_fr22_app_info_opens_the_apps_page_at_the_app() {
        XCTAssertEqual(AppPageLink.package(of: URL(string: "pixel-settings://apps/com.example.notes")!), "com.example.notes")
        XCTAssertEqual(AppPageLink.package(of: URL(string: "Pixel-SETTINGS://Apps/com.example.notes/")!), "com.example.notes")
    }

    func test_fr22_a_link_that_names_no_app_opens_nothing() {
        XCTAssertNil(AppPageLink.package(of: URL(string: "pixel-settings://apps/notes")!))
        XCTAssertNil(AppPageLink.package(of: URL(string: "pixel-settings://apps/..%2Fevil")!))
        XCTAssertNil(AppPageLink.package(of: URL(string: "pixel-settings://memory/com.example.notes")!))
        XCTAssertNil(AppPageLink.package(of: URL(string: "https://apps/com.example.notes")!))
        XCTAssertNil(AppPageLink.package(of: URL(string: "pixel-settings://apps/")!))
    }

    func test_fr15_a_click_on_update_news_opens_the_updates_page() {
        XCTAssertTrue(AppPageLink.isUpdates(URL(string: "pixel-settings://updates")!))
        XCTAssertTrue(AppPageLink.isUpdates(URL(string: "Pixel-SETTINGS://Updates/")!))
        XCTAssertFalse(AppPageLink.isUpdates(URL(string: "pixel-settings://apps/com.example.notes")!))
        XCTAssertFalse(AppPageLink.isUpdates(URL(string: "pixel-settings://updates/evil")!))
        XCTAssertFalse(AppPageLink.isUpdates(URL(string: "https://updates")!))
        XCTAssertNil(AppPageLink.package(of: URL(string: "pixel-settings://updates")!))
    }
}
