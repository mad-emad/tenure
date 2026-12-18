// The demo's made-up company (09-demo.md roster, `DemoRoster` in the API): number, name, job
// title, department and how many days ago the person joined. The landing designs draw it, so a
// visitor meets the same 56 people the demo holds. `number` is also the picture's place in
// `assets/people.webp`.
export type RosterPerson = {
  number: number;
  name: string;
  title: string;
  department: string;
  joinedDaysAgo: number;
};

const person = (
  number: number,
  name: string,
  title: string,
  rest: [department: string, joinedDaysAgo: number],
): RosterPerson => ({ number, name, title, department: rest[0], joinedDaysAgo: rest[1] });

export const roster: readonly RosterPerson[] = [
  person(1, "Sofia Lindqvist", "Chief Executive Officer", ["Leadership", 2190]),
  person(2, "Amara Okafor", "Head of People", ["People & Operations", 1460]),
  person(3, "Hannah Vogel", "People Partner", ["People & Operations", 980]),
  person(4, "Isabela Ferreira", "Talent Acquisition Partner", ["People & Operations", 610]),
  person(5, "Yusuf Demir", "Office and Operations Manager", ["People & Operations", 1720]),
  person(6, "Mia Virtanen", "People Operations Specialist", ["People & Operations", 400]),
  person(7, "Imran Siddiqui", "IT Support Specialist", ["People & Operations", 830]),
  person(8, "Hiroshi Yamamoto", "Finance Director", ["Finance", 2010]),
  person(9, "Olga Ivanova", "Senior Accountant", ["Finance", 1380]),
  person(10, "Kofi Asante", "Compensation Analyst", ["Finance", 720]),
  person(11, "Laura Gómez", "Financial Analyst", ["Finance", 505]),
  person(12, "Benjamin Cohen", "Accounts Payable Specialist", ["Finance", 300]),
  person(13, "Rohan Mehta", "VP of Engineering", ["Engineering", 1900]),
  person(14, "Mateo Fernández", "Engineering Lead, Platform", ["Engineering", 1240]),
  person(15, "Lina Haddad", "Software Engineer, Platform", ["Engineering", 690]),
  person(16, "Diego Romero", "Senior Software Engineer, Platform", ["Engineering", 1100]),
  person(17, "Freya Nilsen", "Software Engineer, Platform", ["Engineering", 450]),
  person(18, "Kwame Mensah", "Site Reliability Engineer, Platform", ["Engineering", 870]),
  person(19, "Aisha Rahman", "Engineering Lead, Web", ["Engineering", 1095]),
  person(20, "Lucas Moreau", "Senior Frontend Engineer", ["Engineering", 1300]),
  person(21, "Mei Lin Chen", "Frontend Engineer", ["Engineering", 560]),
  person(22, "Rafael Costa", "Frontend Engineer", ["Engineering", 780]),
  person(23, "Zeynep Arslan", "Full-Stack Engineer", ["Engineering", 350]),
  person(24, "Oliver Bennett", "Junior Frontend Engineer", ["Engineering", 6]),
  person(25, "Tomasz Nowak", "Engineering Lead, Data", ["Engineering", 1500]),
  person(26, "Ananya Krishnan", "Data Engineer", ["Engineering", 640]),
  person(27, "Jonas Weber", "Senior Data Engineer", ["Engineering", 1150]),
  person(28, "Thandiwe Dlamini", "Data Analyst", ["Engineering", 0]),
  person(29, "Nikolai Petrov", "Machine Learning Engineer", ["Engineering", 740]),
  person(30, "Yuki Tanaka", "Analytics Engineer", ["Engineering", 420]),
  person(31, "Elena Rossi", "Director of Product", ["Product & Design", 1650]),
  person(32, "Sana Qureshi", "Design Lead", ["Product & Design", 1190]),
  person(33, "Leila Farahani", "Product Designer", ["Product & Design", 530]),
  person(34, "Tobias Becker", "Senior Product Designer", ["Product & Design", 1010]),
  person(35, "Aroha Ngata", "UX Researcher", ["Product & Design", 470]),
  person(36, "Camille Dubois", "Senior Product Manager", ["Product & Design", 1270]),
  person(37, "Ji-ho Park", "Product Manager", ["Product & Design", 600]),
  person(38, "Daniel Okonkwo", "Product Manager", ["Product & Design", 380]),
  person(39, "Carlos Mendoza", "VP of Sales", ["Sales", 1800]),
  person(40, "Fatima Zahra El Idrissi", "Sales Lead, International", ["Sales", 1120]),
  person(41, "Ahmed Karim", "Account Executive", ["Sales", 700]),
  person(42, "Eleni Papadopoulos", "Account Executive", ["Sales", 560]),
  person(43, "Bogdan Ionescu", "Account Executive", ["Sales", 900]),
  person(44, "Nadia Kowalczyk", "Sales Development Representative", ["Sales", 260]),
  person(45, "Patrick O'Brien", "Sales Lead, Americas", ["Sales", 1330]),
  person(46, "Grace Wanjiru", "Account Executive", ["Sales", 820]),
  person(47, "Ethan Brooks", "Account Executive", ["Sales", 1040]),
  person(48, "Valentina Ruiz", "Sales Development Representative", ["Sales", 330]),
  person(49, "Maria Santos", "Head of Customer Support", ["Customer Support", 1580]),
  person(50, "Arjun Nair", "Support Team Lead", ["Customer Support", 1210]),
  person(51, "Linh Nguyen", "Support Specialist", ["Customer Support", 640]),
  person(52, "Pedro Alves", "Support Specialist", ["Customer Support", 980]),
  person(53, "Chloe Martin", "Senior Support Specialist", ["Customer Support", 1060]),
  person(54, "Omar Farouk", "Support Specialist", ["Customer Support", 520]),
  person(55, "Ana Tupou", "Support Specialist", ["Customer Support", 290]),
  person(56, "Kateryna Melnyk", "Support Specialist", ["Customer Support", 470]),
];

/** How long someone has been with the company, in the words of a badge: "4 years", "6 days". */
export function tenureOf({ joinedDaysAgo }: RosterPerson): string {
  if (joinedDaysAgo >= 365) {
    const years = Math.floor(joinedDaysAgo / 365);
    return years === 1 ? "1 year" : `${String(years)} years`;
  }
  if (joinedDaysAgo >= 60) {
    return `${String(Math.floor(joinedDaysAgo / 30))} months`;
  }
  return joinedDaysAgo <= 1 ? "New this week" : `${String(joinedDaysAgo)} days`;
}
