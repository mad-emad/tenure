import { describe, expect, it } from "vitest";
import type { GetOrgChartNode } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { buildOrgTree } from "./org-tree";

const person = (id: string, managerId: string | null, directReports = 0): GetOrgChartNode => ({
  id,
  name: id,
  jobTitle: "Engineer",
  department: null,
  pictureUrl: null,
  managerId,
  directReports,
});

const shape = (nodes: ReturnType<typeof buildOrgTree>): unknown =>
  nodes.map((node) => [node.id, shape(node.reports)]);

describe("buildOrgTree", () => {
  it("ORG-36 nests each person under their manager, keeping the list order", () => {
    const tree = buildOrgTree([
      person("ana", null, 1),
      person("ben", "ana", 2),
      person("chen", "ben"),
      person("dara", "ben"),
    ]);
    expect(shape(tree)).toEqual([
      [
        "ana",
        [
          [
            "ben",
            [
              ["chen", []],
              ["dara", []],
            ],
          ],
        ],
      ],
    ]);
  });

  it("ORG-37 draws a person whose manager is not shown as a root", () => {
    const tree = buildOrgTree([person("ben", "ana", 1), person("chen", "ben")]);
    expect(shape(tree)).toEqual([["ben", [["chen", []]]]]);
    expect(tree[0]?.directReports).toBe(1);
  });

  it("links each person when given a link", () => {
    const [root] = buildOrgTree([person("ana", null)], routes.person);
    expect(root?.href).toBe("/people/ana");
    expect(root?.person.secondary).toBe("Engineer");
  });
});
