export interface Recipe {
  id: number;
  title: string;
  description: string;
  instructions: string;
  durationInMinutes: number;
  difficulty: number;
  category: number;
  status: number;
  userId: number;
  averageRating?: number;
  ratingCount?: number;
  imageUrl?: string | null;
  ingredients: RecipeIngredient[];
}

export interface RecipeIngredient {
  ingredientId: number;
  name: string;
  quantity: number;
  unit: string;
}
